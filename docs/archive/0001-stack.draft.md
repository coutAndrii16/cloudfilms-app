# ADR-0001: Вибір технологічного стеку

| |                                                           |
|---|-----------------------------------------------------------|
| **Статус** | Прийнято 04.12.2026                                       |
| **Дата** | 04.12.2026                                                |
| **Пов'язане** | PROJECT.md                                                |
| **Наступні ADR** | 0002 - Автентифікація (S7) · 0003 - Деплой і відкат (S15) |

## Контекст

CloudFilms - вебзастосунок **бронювання квитків у кінотеатри** (мережа, сеанси, схема залу з вибором місць). Обмеження і фактори:

- **Команда:** 4 особи; Full-Stack - Андрій, DevOps - Павло, Frontend/Design - Олексій, Frontend/Database - Олександр. Тижневі спринти гуртка: КТ1 22.12 (працює локально, CI зелений), КТ2 13.04 (HTTPS у Azure), demo day 25.05.
- **Еталон:** демо Movies - та сама цільова архітектура (App VM з контейнерами + Azure PaaS через private endpoints, IaC, CI/CD, без секретів у Git). Стек повинен дозволити відтворити ці патерни.
- **Домен:** мультимовність uk/en; три рівні доступу (анонім / зареєстрований: Google + пароль + OTP / адмін: Entra ID); зовнішні джерела - TMDB (метадані, постери, URL трейлерів), OSM/Nominatim (геокодинг кінотеатрів), LiqPay (оплата, після S14). Географія - Україна.
- **Схема БД** спроєктована під T-SQL - чернетка в CloudFilms.pdf **(не апрувнута).**

## Рішення

### Фронтенд (SPA, `frontend/`)

| Технологія | Роль |
|---|---|
| **React 19 + TypeScript + Vite** | каркас SPA, статика за nginx |
| **TanStack Query** | серверний стан: кеш, refetch, live-оновлення схеми місць |
| **Redux Toolkit** | клієнтський стан: чернетка бронювання (фільм→сеанс→місця), кошик бару, обраний кінотеатр. Дані API у Redux **не** кладемо |
| React Router, Tailwind CSS + shadcn/ui, react-hook-form + zod, i18next (uk/en), Leaflet + OSM (карта кінотеатрів), qrcode.react (квиток), генерація типів з OpenAPI (openapi-typescript/orval), ESLint + Prettier, Vitest |

### Бекенд (модульний моноліт, `src/`)

| Технологія | Роль |
|---|---|
| **ASP.NET Core 10 (LTS) + C#** | Api (контролери за модулями) і Worker — два запускні проєкти; Application/Domain/Infrastructure — бібліотеки |
| **EF Core 10** | основний доступ до БД + **міграції** (єдиний спосіб зміни схеми, DoD); один DbContext, схеми через `ToTable("…", "schema")` |
| **Dapper** | точково, на 2–3 гарячих читаннях (схема залу, стрічка фільмів) — лише після профілювання |
| ASP.NET Core Identity + `AddGoogle()` + Microsoft.Identity.Web (Entra ID) | автентифікація; cookie-сесії (HttpOnly/Secure/Lax) + antiforgery; OTP (email-код) на примітивах Identity |
| HealthChecks (`/healthz`, `?deep=1`) · вбудований RateLimiter · HybridCache · Microsoft.Extensions.Http.Resilience (Polly v8) · QRCoder · Microsoft.AspNetCore.OpenApi · Azure Communication Services (email) | інфраструктурні потреби API |

### Дані

| Технологія | Роль |
|---|---|
| **MSSQL Server 2022, контейнер** | розробка/локально (compose) |
| **Azure SQL Database** | прод; тариф — окреме рішення DevOps (рекомендовано Basic). Entra-only, private endpoint; застосунок без DDL-прав, міграції застосовує агент |
| **Azure Storage Queue** | черга `tmdb-import` (імпорт з TMDB) + рідкі `geo-refresh` |
| **Azure Blob Storage** | постери (контейнер `posters`) |

### Worker

**Один процес** `CloudFilms.Worker` із трьома `BackgroundService`: TmdbImport (черга; ретраї, visibility timeout, отруйні повідомлення), ReleaseNotifications (таймер, вішліст), BookingHoldExpiration (таймер). Ідемпотентність усіх задач (upsert за tmdbId; позначки «занотифіковано»; повторне звільнення Expired — no-op).

### Redis (свідомо додано для практики команди)

| Роль | Деталь |
|---|---|
| **HybridCache L2** | кеш фільмів/сеансів/схеми залу, спільний для Api і Worker, переживає деплой |
| **OTP-коди** | ключі з TTL 600 с + лічильник спроб (`INCR`); ефемерні дані не йдуть у SQL |
| Деплой | локально — контейнер у compose; **у хмарі — контейнер на App VM** (Ansible-роль, $0), не публікується назовні, пароль із Key Vault |
| Межі | **не** для сесій (cookie), **не** для бронювань/місць (тільки SQL: унікальний індекс + транзакція) |

### Інфраструктура, DevOps, процес

Docker (multi-stage, non-root) + Compose · cloud-init · **Terraform** (bootstrap/stack, remote state) · **Ansible** (common/dotnet/nginx/app_service/certbot/sql_user/redis) · nginx (TLS, rate limit, security headers) · certbot DNS-01 · **Azure Pipelines** (Environment-апруви) · Key Vault + Managed Identity · Private Endpoints/NSG · сканери: gitleaks, audit залежностей, Trivy, checkov, tflint, Semgrep/CodeQL, SBOM · OpenTelemetry → Application Insights + Log Analytics + Grafana · Azure Boards, trunk-based, Conventional Commits, захищений main.

## Наслідки

**Позитивні:** один мовний діалект SQL локально і в проді; міграції та доступ до БД в одному інструменті; патерни Movies (деплой-відкат, sql_user, pipelines) переносяться майже дослівно; фронтендери працюють за згенерованим з OpenAPI контрактом незалежно від бекенду.

**Ціна/ризики (усвідомлені):**
- Identity доведеться кастомізувати під схему `auth.*` (власний IUserStore або адаптація схеми) — робота в S7.
- Redis — додатковий сервіс в експлуатації: роль Ansible, моніторинг, пароль із Key Vault (безпека на Павлі).
- Dapper додається тільки після профілювання — дисципліна «спершу EF, потім оптимізації».
- MSSQL-контейнер — x64 (на ARM-машинах Members можуть знадобитися образи SQL Server 2025 — перевірити при налаштуванні compose).
- .NET 10 SDK потрібен на build-агенті (cloud-init) і на VM (runtime або self-contained образи).

**Вимоги, що випливають (у DoD/контракт):** схема БД змінюється лише міграціями EF (застосовує агент); контракт Frontend↔API — лише через OpenAPI у PR; секрети — тільки Key Vault/`.env` поза Git.
