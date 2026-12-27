# CloudFilms — Архітектура (C4)

## 1. Рівень 1 — Контекст (C4 L1)

**CloudFilms** — вебсистема бронювання квитків на сеанси в кінотеатрах України
(орієнтир — сайт мережі Multiplex). Перегляд фільмів онлайн не передбачений.

| Актор | Що робить |
|---|---|
| Глядач (анонім) | переглядає фільми, сеанси, трейлери; обирає кінотеатр на карті; бронює без реєстрації (ADR-0006) |
| Зареєстрований глядач | те саме + історія, вішліст «скоро в прокаті», знижки |
| Адміністратор | каталог (імпорт з TMDB), сеанси, перевірка квитків, аналітика; вхід через Entra ID на окремому хості (ADR-0014) |

| Зовнішня система | Що дає | Протокол |
|---|---|---|
| TMDB | метадані фільмів, постери й фони, ключі трейлерів | REST/JSON + HTTPS |
| YouTube | відтворення трейлерів | HTTPS, iframe з браузера |
| Google | вхід зареєстрованих | OAuth 2.0 / OIDC |
| Microsoft Entra ID | вхід адміністраторів | OIDC + PKCE |
| OSM / Nominatim | координати кінотеатрів (разовий імпорт); тайли карти | HTTPS |
| Azure Communication Services | email: квитки, OTP, сповіщення | HTTPS |
| LiqPay | оплата (після S14) | HTTPS redirect + webhook |
| Apple Wallet / Google Wallet | пас квитка в телефоні (фаза 2) | HTTPS |

```mermaid
flowchart LR
    g["Глядач (анонім)"] --> cf
    r["Зареєстрований"] --> cf
    a["Адміністратор"] --> cf
    cf["CloudFilms<br/>бронювання квитків"] --> tmdb["TMDB"]
    cf --> gg["Google"]
    cf --> ent["Entra ID"]
    cf --> acs["ACS (email)"]
    cf -.-> lq["LiqPay (після S14)"]
    cf -.-> nom["Nominatim (разово)"]
    cf -.-> wal["Apple / Google Wallet (фаза 2)"]
    g --> yt["YouTube (трейлери)"]
    g --> osm["OSM-тайли (карта)"]
```

## 2. Рівень 2 — Контейнери (C4 L2)

| Контейнер | Технологія | Відповідальність |
|---|---|---|
| SPA | React 19 + TypeScript + Vite | інтерфейс глядача й адміна; дані через GraphQL (TanStack Query), файли й вхід — REST; постери читає з Blob напряму; Redux Toolkit — чернетка бронювання, кошик бару |
| nginx | контейнер | єдина вхідна точка: TLS (certbot DNS-01), rate limit, security headers, статика SPA, проксі WebSocket; окремий server-блок `admin.<domain>` з allow-list |
| Api | ASP.NET Core 10 | GraphQL `/graphql` + `/admin/graphql`; REST: `/healthz`, `/auth/*`, вебхуки, файли; SignalR `/hubs/seats` (фаза 2); модулі: Catalog, Cinema, Booking, Orders, Auth, Notifications, Tickets, Discounts |
| Worker | .NET Worker Service | BackgroundServices: TmdbImport (черга), ReleaseNotifications (таймер), BookingHoldExpiration (таймер); після S14 — TicketDocuments (PDF), споживачі доменних подій |
| Redis | контейнер на VM | HybridCache L2, OTP з TTL (ADR-0003); backplane для SignalR (фаза 2) — [redis.md](redis.md) |
| Azure SQL | PaaS | транзакційні дані (9 схем — [database.md](database.md)); застосунок без DDL-прав |
| Blob медіа | PaaS, акаунт відкритий з інтернету | `posters`, `thumbnails` (робить Worker, як у Movies), `backdrops` — з TMDB; браузер читає напряму (ADR-0018) |
| Blob даних | PaaS, private endpoint | `tickets` — PDF; `documents` — приватний |
| Queue | PaaS, в акаунті даних | `tmdb-import` (+ `tmdb-import-poison`) |
| RabbitMQ | контейнер на VM | доменні події (`booking.paid`) — після S14 (ADR-0012) — [messaging.md](messaging.md) |
| Key Vault | PaaS | секрети: TMDB, Redis, Google, Entra, ACS; пізніше LiqPay і гаманець |

Локально обидва акаунти Blob і Queue замінює Azurite у compose. Імпорт з TMDB
покроково — [tmdb-import.md](tmdb-import.md); розподіл EF Core і Dapper —
[data-access.md](data-access.md).

```mermaid
flowchart LR
    subgraph browser["Браузер"]
        spa["SPA (React)"]
    end
    subgraph vm["App VM — контейнери"]
        nginx["nginx"] --> api["Api (ASP.NET Core)"]
        worker["Worker (.NET)"]
        redis[("Redis")]
    end
    subgraph paas["Azure PaaS — через private endpoints"]
        sql[("Azure SQL")]
        data[("Blob даних: квитки, документи<br/>Queue: tmdb-import")]
        kv[("Key Vault")]
    end
    media[("Blob медіа: постери, фони<br/>акаунт відкритий з інтернету")]
    spa -->|"1 GraphQL / REST, HTTPS 443"| nginx
    spa -->|"5 постери напряму, HTTPS"| media
    api --> sql
    api --> data
    api --> redis
    api --> kv
    worker --> data
    worker --> sql
    worker -->|"9 запис постерів, MI"| media
    worker --> redis
    worker --> tmdb["TMDB"]
    worker --> acs["ACS (email)"]
```

## 3. Потоки даних

Жирним — потоки з секретами або привілейованим доступом: перші цілі threat-model.
Межі: **Internet → VM**, **Internet → PaaS** (публічний акаунт медіа),
**VM → PaaS** (private endpoints), **VM → Internet**, **агент → VM**.

| # | Потік | Дані | Захист | Межа |
|---|---|---|---|---|
| 1 | Браузер → nginx (`cloudfilms.<domain>`) | SPA, GraphQL/REST, cookie-сесія | HTTPS, TLS 1.2+ | **Internet → VM** |
| 2 | nginx → Api | проксовані запити | HTTP :8080 усередині docker-мережі | ні (одна VM) |
| 3 | Адмін → nginx (`admin.<domain>`) → Api | адмін-схема GraphQL, файли | HTTPS + allow-list у nginx + Entra ID | **Internet → VM** |
| 4 | Api → Azure SQL | каталог, сеанси, бронювання, квитки | TDS 1433 + TLS, PE, MI | **VM → PaaS** |
| 5 | Браузер → Blob медіа | постери й фони — публічний контент | HTTPS; анонімне читання лише зображень | **Internet → PaaS** |
| 6 | Api → Queue `tmdb-import` | `{"tmdbId": 8121}` — адмін додає фільм або планувальник | HTTPS, PE, MI | **VM → PaaS** |
| 7 | Worker ← Queue | повідомлення, щонайменше один раз | HTTPS, PE, MI | **VM → PaaS** |
| **8** | Worker → TMDB API | метадані; ключ у заголовку | HTTPS; **ключ — із Key Vault** | **VM → Internet** |
| 9 | Worker → CDN TMDB → Blob медіа | постери й фони | HTTPS; запис у Blob через MI | **VM → Internet / PaaS** |
| 10 | Worker → Azure SQL | upsert каталогу за `tmdbId` | TDS + TLS, PE, MI | **VM → PaaS** |
| 11 | Api / Worker → Redis | кеш L2, OTP (TTL 600 с), інвалідація | RESP, пароль, без публічного доступу | ні (одна VM) |
| **12** | Api / Worker → Key Vault | усі секрети | HTTPS, PE, MI | **VM → PaaS** |
| 13 | Google-вхід | браузер ↔ Google; callback на Api | HTTPS | **Internet** |
| 14 | Entra-вхід адміна | браузер ↔ Entra ID; callback на Api | HTTPS | **Internet** |
| 15 | Worker / Api → ACS | листи: квитки, OTP, «вийшов у прокат» | HTTPS; ключ із KV | **VM → Internet** |
| 16 | Скрипт геокодування → Nominatim | разовий імпорт координат кінотеатрів | HTTPS, User-Agent | **VM → Internet** |
| 17 | Браузер → YouTube / OSM-тайли | трейлери (iframe), карта Leaflet | HTTPS | **Internet** |
| 18 | Api / Worker → Application Insights | логи, трейси, метрики (OpenTelemetry) | HTTPS | **VM → PaaS** |
| 19 | Worker → Blob даних `tickets` → ACS | PDF квитка після оплати (після S14) | PE, MI | **VM → PaaS / Internet** |
| 20 | Браузер ↔ Api `/hubs/seats` | WebSocket: стан місць (фаза 2) | WSS через nginx | **Internet → VM** |
| 21 | LiqPay → Api вебхук | callback оплати з підписом (після S14) | HTTPS, перевірка підпису, ідемпотентність | **Internet → VM** |
| 22 | Api → Apple / Google Wallet | пас квитка (фаза 2) | HTTPS; облікові дані з KV | **VM → Internet** |
| 23 | Api → RabbitMQ → Worker | доменні події через outbox (після S14) | AMQP усередині VM | ні (одна VM) |
| **24** | Agent → App VM (dev і prod) | Ansible, релізи | SSH лише з підмережі агентів | **агент → VM** |
| 25 | Agent → Azure DevOps | опитування завдань, логи | HTTPS 443, тільки outbound | **агент → Internet** |
| 26 | Браузер → Api `/api/files/*` → Blob даних | PDF квитка — приватний, на відміну від постерів | HTTPS, токен із листа, PE, MI | **Internet → VM → PaaS** |

## 4. Розгортання (Deployment)

Два середовища — dev і prod (ADR-0008). До міграції в хмару роль dev виконує
Multipass-VM на ПК команди. Хід деплою й відкат — [delivery.md](../delivery.md).

| Вузол (prod) | Що на ньому | Примітки |
|---|---|---|
| Azure DevOps (SaaS) | три репозиторії, Boards, Pipelines; Environments `cloudfilms-dev`, `cloudfilms-prod` | план → approval → apply |
| Build agent VM (self-hosted) | Terraform, Ansible, .NET SDK | без вхідних портів; state — Storage, shared keys off |
| App VM | контейнери: nginx, Api, Worker, Redis (пізніше RabbitMQ) | 443/80 з Internet; SSH — лише від агентів |
| App VM (dev) | ті самі контейнери, менший розмір | автозупинка поза робочим часом |
| Azure SQL (prod / dev) | бази даних; Entra-only, public access off | тариф — питання №1 (рекомендовано Basic) |
| Storage — медіа (prod / dev) | `posters`, `thumbnails`, `backdrops` | відкритий з інтернету: анонімне читання рівня Blob; shared access key off; запис — MI Worker-а |
| Storage — дані (prod / dev) | `tickets`, `documents`; черга `tmdb-import` | public access off, private endpoint, MI |
| Key Vault (prod / dev) | секрети | RBAC, PE, soft delete |
| Azure DNS + certbot | зона, TXT для DNS-01, автопоновлення | сертифікат покриває обидва хости |
| App Insights + Log Analytics | спостережуваність | [logging.md](logging.md) |

Топологія VNet — **не вирішено** (S5/S9): одна VNet з підмережами (аплікаційна,
агентська, PE) або hub-spoke як у Movies. Обидва варіанти сумісні з потоками
вище; рішення зафіксується окремим ADR.

```mermaid
flowchart TB
    subgraph az["Azure"]
        subgraph mgmt["mgmt: build agent VM (no inbound)"]
            agent["agent"]
        end
        subgraph dev["dev: App VM"]
            vmdev["nginx · Api · Worker · Redis"]
        end
        subgraph app["prod: App VM + private endpoints"]
            vm["nginx · Api · Worker · Redis"]
            pe["Private endpoints: SQL · Blob даних · Queue · KV"]
        end
        paas2["Azure SQL · Storage даних · Key Vault · App Insights"]
        media2["Blob медіа (відкритий з інтернету)"]
    end
    ado["Azure DevOps"] -->|"25 poll (outbound)"| agent
    agent -->|"24 SSH: Ansible, деплой"| vmdev
    agent -->|"24 SSH: Ansible, деплой"| vm
    vm --> pe --> paas2
    user["Глядач / адмін"] -->|"1 HTTPS 443"| vm
    user -->|"5 постери HTTPS"| media2
```

## 5. Single points of failure (усвідомлені)

| SPOF | Чому прийнято | Продакшн-фікс |
|---|---|---|
| Одна App VM | вартість | 2 VM за Load Balancer / VMSS, cross-AZ |
| Один build agent | не на шляху користувача | 2+ агенти в пулі |
| Azure SQL Basic, без репліки | ~$5/міс | zone-redundant + geo-replica + failover group |
| Storage LRS | вартість | ZRS/GZRS |
| TLS-сертифікат на VM | простота | Application Gateway / Front Door з managed certs |
| Один регіон | обсяг проєкту | paired region + Front Door |
| Redis і RabbitMQ на тій самій VM | кеш і черга відновні | окремий вузол або managed-сервіс |

## 6. Що де зберігається

| Сховище | Що | Хто пише |
|---|---|---|
| Azure SQL | усе транзакційне: каталог, сеанси, замовлення, квитки, повернення, користувачі, верифікації, аудит | Api, Worker |
| Blob медіа `posters`, `thumbnails`, `backdrops` | постери, мініатюри й фони з TMDB — публічні | Worker |
| Blob даних `tickets` | PDF замовлення — приватні | Worker |
| Blob даних `documents` | завантажені студентські документи — приватні | Api |
| Queue `tmdb-import` | повідомлення про імпорт | Api, планувальник |
| Redis | кеш L2, OTP з TTL — [redis.md](redis.md) | Api, Worker |
| Key Vault | секрети | DevOps |
| Log Analytics | логи, трейси, метрики | усі |
| YouTube | самі трейлери (ключ у SQL) | — |

## 7. Розбіжності з чернеткою CloudFilms.pdf (с. 13) і з ранніми записами

| У PDF або ранніх записах | У цьому документі | Чому |
|---|---|---|
| «Neon_25» як джерело сеансів | сеанси веде адмін; зовнішні дані — лише TMDB | послуга не обрана й не апрувнута |
| Google Places API для координат | Nominatim/OSM (разовий імпорт), Lat/Lng у `cinema.Cinemas` | безкоштовно, без ключа |
| Worker «імпортує трейлери й надсилає листи» | TmdbImport · ReleaseNotifications · BookingHoldExpiration (після S14 — документи й події) | ADR-0016, ADR-0012 |
| «Файли фільмів у NoSQL-сховищі» | Blob — лише зображення; трейлер — YouTube-ключ у SQL (як і в Movies) | ADR-0016 |
| Постери через Api (`/media/*`), сховище без публічного доступу | браузер читає з публічного акаунту медіа; приватні дані — в окремому акаунті | ADR-0018 |
| Замовлення = квиток; скасування всім бронюванням | замовлення → позиції → квиток на місце; повернення по позиціях | ADR-0019 |
| `auth.SheerIdVerifications` | `loyalty.StudentVerifications` — домен або PDF | ADR-0015, ADR-0020 |
| Лише REST + OpenAPI | GraphQL + REST | ADR-0007 |
| Trunk-based, одне середовище | `main` + `develop`, dev і prod | ADR-0008 |
| Власний `IUserStore` під схему `auth.*` | таблиці ASP.NET Core Identity у схемі `auth` | схема не апрувнута — простіше підігнати схему |

## 8. Питання та остаточні відповіді

| № | Питання | Відповідь | Де записано |
|---|---|---|---|
| 1 | Azure SQL: тариф | Basic (не serverless); dev — окрема база мінімального тарифу; підтверджує Павло | Уточнення 06.12 |
| 2 | Доступ до даних | EF Core 10 + Dapper точково | ADR-0002, [data-access.md](data-access.md) |
| 3 | Схема входу | Identity + OTP (Redis) + Google; адмін — Entra ID | ADR-0005, ADR-0014 |
| 4 | Допомога з входом | S7–S8: модуль Auth пишеться разом | [backlog.md](../backlog.md), E4 |
| 5 | MVP-беклог | 34 stories у 10 епіках | [backlog.md](../backlog.md) |
| 6 | Структура Worker-а | один процес, BackgroundService-и; імпорт TMDB — через чергу | [tmdb-import.md](tmdb-import.md) |
| 7 | Гео-воркер | не потрібен: разовий геокодинг через Nominatim | — |
| 8 | Анонімне бронювання | email + OTP | ADR-0006 |
| 9 | Платежі | LiqPay hosted checkout + вебхук; спершу фейк-шлюз | Уточнення 06.12, ADR-0012 |
| 10 | Що в Redis | кеш L2 і OTP; сесії — в cookie | ADR-0003, [redis.md](redis.md) |
| 11 | Черги й RabbitMQ | Storage Queue — завдання імпорту; RabbitMQ — події, по черзі на кожного споживача | [messaging.md](messaging.md) |
| 12 | Постери напряму з Blob | так: окремий акаунт медіа з анонімним читанням | ADR-0018 |
| 13 | Кілька квитків і повернення | замовлення → позиції → квиток на місце; повернення по позиціях | ADR-0019 |
| — | VNet: одна чи hub-spoke | відкрито до S5/S9 | — |
| — | Схема БД з PDF | перепроєктовано: 9 схем, 38 таблиць, міграції хвилями; доступи — окремі користувачі бази | ADR-0020, ADR-0021 |

## 9. Супровідні документи

| Документ | Що в ньому |
|---|---|
| [scheme.md](scheme.md) | та сама система простими лініями: хто де живе, постери, Redis, події, квиток, локально/хмара |
| [tmdb-import.md](tmdb-import.md) | імпорт з TMDB: черга → Worker → Blob → SQL, віддача постерів, Azurite, хто що робить |
| [redis.md](redis.md) | що лежить у Redis: кеш L2, OTP, чому сесії в cookie, поведінка при відмові |
| [messaging.md](messaging.md) | Storage Queue і RabbitMQ: хто що читає, outbox, схема |
| [data-access.md](data-access.md) | EF Core і Dapper: хто за що відповідає, правила, приклад |
| [database.md](database.md) | схема БД: таблиці, стани, хвилі міграцій, uk/en, NoSQL, доступи |
| [logging.md](logging.md) | джерела логів, рівні, зберігання, запити, алерти |
| [backup.md](backup.md) | що бекапимо, як часто, RPO/RTO, репетиція відновлення |
| [patterns.md](patterns.md) | патерни: що одразу, що коли впремося |
| [delivery.md](../delivery.md) | гілки, середовища, CI/CD, тест-флоу, міграції, процес |
| [contract.md](../contract.md) | контракт «код ↔ середовище» |
| ADR-0001…0019 — [../](../README.md) | рішення за шаблоном гуртка |
