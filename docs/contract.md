# Контракт «код ↔ середовище» CloudFilms

Status: Proposed (чернетка; ⬜ — заповнює Павло)
Date: 2026-12-06 (редакція 4)
Deciders: Андрій (код), Павло (середовище, CI/CD)

> Це інтерфейс між роботою розробника і DevOps. Поки він не змінюється — обидва
> працюють паралельно і не чекають одне одного. Зміна контракту — тільки через
> PR із цим файлом і схваленням обох. Після створення репозиторію лягає в
> `docs/contract.md` і линкується з README.
>
> **Редакція 2 (06.12):** API розділено на GraphQL + REST ([ADR-0007](adr/0007-api-graphql.md));
> міграції — через бандл EF; два середовища і `develop` ([ADR-0008](adr/0008-branching-and-environments.md));
> окремий хост адмінки ([ADR-0014](adr/0014-admin-access.md)); WebSocket для
> SignalR ([ADR-0011](adr/0011-realtime-signalr.md)); Azurite для локальної роботи
> зі сховищем ([ADR-0016](adr/0016-tmdb-media.md)).
>
> **Редакція 3 (07.12):** локальні секрети (рядок підключення до БД, пароль Redis,
> ключ TMDB і ін.) схожуються у `dotnet user-secrets` (User Secrets), а не в
> репозиторії; код читає їх рівно як змінні середовища контракту §2. У Docker і
> на VM вони подані як змінні оточення. У хмарі — Key Vault через Managed Identity.
>
> **Редакція 4 (14.12):** постери віддаються з публічного акаунту медіа напряму
> ([ADR-0018](adr/0018-public-media-blob.md)): `STORAGE_BLOB_URL` замінено на
> `STORAGE_DATA_BLOB_URL` і `STORAGE_MEDIA_BLOB_URL`, додано
> `MEDIA_PUBLIC_BASE_URL`; маршрут `/media/*` прибрано.

## 1. Команди — однакові локально і в CI

| Дія | Команда | Хто пише |
|---|---|---|
| Підняти все (Api, Worker, SPA, SQL, Redis, Azurite) | `docker compose up --build` | Павло |
| Тести | `dotnet test` · `npm run test` (у `frontend/`) | Андрій / фронт |
| Лінт і формат | `dotnet format --verify-no-changes` · `npm run lint` | Андрій / фронт |
| Зібрати | `dotnet build` · `npm run build` | Андрій / фронт |
| Створити міграцію | `dotnet ef migrations add <Name>` | Андрій |
| Зібрати міграційний бандл | `dotnet ef migrations bundle --self-contained --runtime linux-x64 --output artifacts/efbundle` | Андрій |
| Застосувати міграції | `./artifacts/efbundle --connection "$SQL_CONNECTION"` — у пайплайні на агенті | Павло |
| Експортувати API-контракти | `dotnet run --project src/CloudFilms.Api -- schema export --output docs/api/schema.graphql` (для адміна — з іменем схеми); OpenAPI генерується при збірці | Андрій |
| Ручна перевірка API | Postman-колекція `tests/api/` | Андрій |
| Smoke після деплою | `newman run tests/api/cloudfilms.postman_collection.json --folder smoke` | Павло |
| Перевірити контракт | `./scripts/check-contract.sh` — змінні з розділу 2 є в `.env.example`, `/healthz` відповідає розділу 4 | Павло |

Правило: pipeline YAML викликає тільки ці команди. Нова команда = правка контракту.

## 2. Конфігурація — тільки змінні середовища

Застосунок перевіряє обов'язкові змінні при старті й падає з переліком відсутніх.

| Змінна | Хто читає | Обов'язкова | Що це | Секрет |
|---|---|---|---|---|
| `ASPNETCORE_URLS` | застосунок | так | `http://+:8080` | ні |
| `ASPNETCORE_ENVIRONMENT` | застосунок | так | `Development` / `Production` | ні |
| `PUBLIC_URL` | застосунок | так | зовнішня адреса сайту ⬜ | ні |
| `ADMIN_HOSTNAME`, `ADMIN_ALLOWED_CIDRS` | Ansible → nginx | так | хост адмінки і список дозволених адрес ⬜ | ні |
| `SQL_SERVER`, `SQL_DATABASE` | застосунок | у хмарі | хост і база Azure SQL ⬜; вхід через managed identity, без пароля | ні |
| `SQL_CONNECTION_STRING` | застосунок | лише локально | рядок підключення до SQL у compose | так |
| `KEY_VAULT_URI` | застосунок | у хмарі | Key Vault для секретів ⬜ | ні |
| `STORAGE_CONNECTION_STRING` | застосунок | лише локально | Azurite (документований тестовий ключ) | ні |
| `STORAGE_DATA_BLOB_URL` | застосунок | у хмарі | приватний акаунт: PDF квитків, документи ⬜ | ні |
| `STORAGE_MEDIA_BLOB_URL` | Worker | у хмарі | акаунт медіа: Worker пише туди постери ([ADR-0018](adr/0018-public-media-blob.md)) ⬜ | ні |
| `STORAGE_QUEUE_URL` | застосунок | у хмарі | черга у приватному акаунті ⬜ | ні |
| `MEDIA_PUBLIC_BASE_URL` | застосунок | так | адреса, з якої браузер читає постери; локально — Azurite ([architecture/tmdb-import.md](architecture/tmdb-import.md) §4) | ні |
| `STORAGE_QUEUE_NAME` | застосунок | так | `tmdb-import` | ні |
| `REDIS_ENDPOINT` | застосунок | так | `redis:6379` у compose | ні |
| `REDIS_PASSWORD` | застосунок | так | пароль Redis | так |
| `TMDB_API_KEY` | застосунок | так | ключ TMDB | так |
| `AUTH_GOOGLE_CLIENT_ID` | застосунок | так | Google-вхід | ні |
| `AUTH_GOOGLE_CLIENT_SECRET` | застосунок | так | Google-вхід | так |
| `ENTRA_TENANT_ID`, `ENTRA_CLIENT_ID` | застосунок | так | вхід адмінів | ні |
| `ENTRA_CLIENT_SECRET` | застосунок | так | вхід адмінів | так |
| `ENTRA_ADMIN_OBJECT_IDS` | застосунок | так | хто адмін (через кому), доки немає app roles | ні |
| `ACS_CONNECTION_STRING` | застосунок | так | email | так |
| `APPLICATIONINSIGHTS_CONNECTION_STRING` | застосунок | ні | телеметрія | ні |
| `LOGGING__LOGLEVEL__*` | застосунок | ні | рівні логів — [architecture/logging.md](architecture/logging.md) | ні |
| `FEATURES__*` | застосунок | ні | feature flags для недописаних фіч у `develop` | ні |

Пізніше — входять разом із фічами:

| Змінна | Фіча | Секрет |
|---|---|---|
| `LIQPAY_PUBLIC_KEY`, `LIQPAY_PRIVATE_KEY` | платежі | приватний ключ — так |
| `RABBITMQ_URL` | доменні події ([ADR-0012](adr/0012-messaging-rabbitmq.md)) | так |
| `WALLET_GOOGLE_CREDENTIALS`, `WALLET_APPLE_*` | пас у гаманець ([ADR-0010](adr/0010-ticket-documents.md)) | так |

- **У хмарі:** `/etc/cloudfilms/cloudfilms.env` пише Ansible — тільки адреси й ID,
  окремо для dev і prod. Секретів у ньому немає: застосунок читає їх із Key Vault
  через managed identity. До SQL і Storage — теж managed identity, без паролів.
- **Локально:** `.env` (у `.gitignore`) із `.env.example` (у репозиторії, без
  справжніх значень). gitleaks у CI — на випадок, коли секрет потрапить у коміт.
- Заборонено: значення в `appsettings.Production.json`, у коді, в pipeline YAML.

## 3. Порти й адреси

| Що | Слухає | Звідки доступ |
|---|---|---|
| nginx (SPA + проксі) | `80/443` | інтернет; єдина вхідна точка; окремий server-блок для `admin.<domain>` з allow-list |
| Api | `8080`, всередині контейнера | тільки nginx |
| Worker | портів немає | — |
| SQL | `1433` | тільки private endpoint |
| Redis | `6379` | тільки всередині VM, назовні не публікується |
| Azurite | `10000` (Blob), `10001` (Queue) | лише локально, `127.0.0.1` |

nginx проксіює на `http://api:8080`: GraphQL і REST — звичайно; `/hubs/*` — з
заголовками `Upgrade` / `Connection` (WebSocket). Постери браузер читає з акаунту медіа
напряму — через nginx вони не проходять.

## 4. Перевірки стану

| Адреса | Що перевіряє | Коли |
|---|---|---|
| `GET /healthz` | процес живий | liveness, моніторинг |
| `GET /healthz?deep=1` | SQL, Blob (медіа і дані), Queue, Redis | деплой-скрипт на VM |

Відповідь: `200 {"status":"ok"}` або `503 {"status":"degraded"}` із переліком
відмовилих перевірок. Глибока перевірка працює лише для запиту з самої VM (без
`X-Forwarded-For`), зовнішні клієнти завжди отримують поверхневу — як у Movies.
Деплой вважається успішним, тільки якщо глибока перевірка пройшла.

## 5. Логи

Стандартний вивід, JSON, без файлів. Рівні: Development — Debug, у хмарі —
Information. Трейси й метрики — OpenTelemetry → Application Insights; nginx і
платформа — у ту саму Log Analytics. Деталі — [architecture/logging.md](architecture/logging.md).
Не логуємо: паролі, OTP, токени, повні коди квитків, персональні дані.

## 6. Схема БД

Змінюється лише міграціями EF Core з репозиторію. CI збирає бандл, застосовує
пайплайн на агенті (розділ 1); застосунок прав DDL не має. Міграція, вже
злита в `main`, не редагується — тільки нова. Кожна міграція сумісна з
попереднім релізом (expand/contract), щоб відкат образу не ламав базу.
Спершу застосовується до dev-бази, потім — до prod.

## 7. Артефакт

| Образ | Що всередині | Тег |
|---|---|---|
| `cloudfilms-api` | Api, non-root | `sha-<7 символів коміта>` |
| `cloudfilms-worker` | Worker, non-root | той самий тег |
| `cloudfilms-frontend` | статика SPA + nginx | той самий тег |

CI збирає на `develop`; у dev і прод деплояться ті самі образи з тим самим тегом.
Реєстр ⬜ (Павло). Відкат = передеплой попереднього тега.

## 8. Контракт API (Frontend ↔ Api)

| Артефакт | Для чого |
|---|---|
| `docs/api/schema.graphql` | публічна схема GraphQL: каталог, сеанси, бронювання, профіль |
| `docs/api/schema.admin.graphql` | адмін-схема, доступна лише на `admin.<domain>` |
| `docs/api/openapi.yaml` | REST: `/healthz`, `/auth/*`, вебхуки, файли |

Схеми пишуться до коду ендпоінта й експортуються в CI. Фронт генерує типи
(GraphQL Codegen) і клієнта REST із цих файлів. Зміна контракту — в тому ж PR,
що й код. Додати поле або тип можна вільно; прибрати чи перейменувати — тільки
зі схваленням фронту. Деталі — [ADR-0007](adr/0007-api-graphql.md).

## 9. Контракт повідомлень у черзі

Повідомлення в `tmdb-import` — JSON: `{"tmdbId": 8121, "kind": "movie"}`.
Worker обов'язково ідемпотентний (повторна обробка нічого не ламає). Нові поля
додавати можна, перейменовувати — з правкою обох сторін в одному PR. Хід імпорту —
[architecture/tmdb-import.md](architecture/tmdb-import.md). Доменні події
(`booking.paid`) входять разом із RabbitMQ — [ADR-0012](adr/0012-messaging-rabbitmq.md).

## 10. Вихідні дані інфраструктури (S10)

Terraform outputs дають ті самі величини, що й змінні розділу 2: `sql_server`,
`sql_database`, `key_vault_uri`, `data_blob_url`, `media_blob_url`,
`media_public_url`, `queue_url`. Імена не розходяться:
outputs → Ansible `cloudfilms.env.j2` → застосунок. Окремий output на кожне
середовище (dev, prod).

## 11. Гілки і середовища

`main` = прод, `develop` = dev; release — PR `develop` → `main` із fast-forward.
Деталі — [delivery.md](delivery.md), [ADR-0008](adr/0008-branching-and-environments.md).

## Порядок роботи

1. **Разом, один PR:** Андрій заповнює розділи 1 (код), 4, 5, 6, 8, 9; Павло —
   2, 3, 7, 10 і ⬜. Обидва схвалюють.
2. **Андрій — скелет:** рішення, `/`, `/healthz` (+deep), перевірка конфігурації,
   GraphQL-сервер, підключення до SQL, Dockerfile.
3. **Павло — паралельно:** compose (SQL, Redis, Azurite), nginx, `.env.example`,
   pipeline lint → test → build, політики гілок.
4. **Критерій КТ1:** `docker compose up --build` на чистій машині тільки з
   `.env.example` піднімається, `/healthz?deep=1` дає 200, CI зелений.
5. **Зміна контракту:** спершу правиться цей файл, потім код. Додавання
   необов'язкової змінної або поля схеми — достатньо одного рев'ю. Перейменування,
   прибрання, зміна порту чи формату — схвалення обох.
