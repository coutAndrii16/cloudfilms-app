# Фіксація версій технологій

Status: Accepted (ADR-0017, 26.12.2026)
Date: 2026-12-10

Це реєстр фактичних версій CloudFilms. Усі вони зафіксовані **точно**: жодна
залежність не оновлюється «на ходу». Мета — щоб локально, у CI й на VM
виконувався той самий стек.

## Як фіксація діє технічно

| Область | Файл | Механізм захисту |
|---|---|---|
| .NET SDK | `global.json` | `version: 10.0.303`, `rollForward: latestFeature`, `allowPrerelease: false` — інша major-версія (.NET 11) не збереться |
| NuGet | `Directory.Packages.props` | централізовані версії; у `.csproj` — тільки імена пакетів |
| NuGet lock | `packages.lock.json` (кожен проєкт) | CI виконує `dotnet restore --locked-mode` — розходження = помилка |
| `dotnet-ef` | `.config/dotnet-tools.json` | версія = версія EF Core, `dotnet tool restore` її відновлює |
| Node.js | `.nvmrc`, `frontend/package.json` → `engines.node`, `.npmrc`→`engine-strict` | npm падає на іншій версії Node |
| npm | `frontend/package.json` → `packageManager`, `.npmrc` → `save-exact=true` | нові залежності ставляться точно, не `^` |
| npm lock | `frontend/package-lock.json` | `npm ci` — точне дерево |
| Docker | `Dockerfile` × 3 | точні immutable-теги, без `latest` |
| GitHub Actions | `.github/workflows/ci.yml` | Actions закріплені за commit SHA, образи — за точним тегом |
| Оновлення залежностей | `.github/dependabot.yml` | Dependabot щотижня відкриває PR `chore(deps): …`: minor і patch — групою, major — лише вручну; цей файл правлять у тому ж PR |

## Версії

### .NET (SDK 10.0.303, EF Core 10.0.16)

| Пакет | Версія |
|---|---|
| ASP.NET Core / EF Core (10.0.16) | `Microsoft.EntityFrameworkCore*`, `Microsoft.AspNetCore.*` |
| Microsoft.Identity.Web | 4.18.0 |
| Microsoft.Extensions.Hosting / Logging.Console / Diagnostics.HealthChecks | 10.0.0 |
| Microsoft.Extensions.Http.Resilience | 9.0.0 |
| Dapper | 2.1.100 |
| Azure.Storage.Blobs | 12.30.2 |
| Azure.Storage.Queues | 12.28.2 |
| Azure.Identity | 1.21.0 |
| Azure.Extensions.AspNetCore.Configuration.Secrets | 1.5.2 |
| QRCoder | 1.9.0 |
| FluentValidation (+ DI) | 10.0.4 |
| HotChocolate.AspNetCore | 15.5.0 |
| OpenTelemetry.* | 1.21.0 |
| Azure.Monitor.OpenTelemetry.AspNetCore | 1.6.0 |
| xunit / xunit.runner.visualstudio | 2.9.3 / 4.0.2 |
| Microsoft.NET.Test.Sdk | 18.13.0 |
| coverlet.collector | 10.0.1 |
| dotnet-ef | 10.0.16 |

### Фронтенд (Node 24.18.0, npm 11.16.0)

| Пакет | Версія |
|---|---|
| React / React DOM | 19.3.1 |
| react-router | 8.5.3 |
| @tanstack/react-query | 5.108.6 |
| @reduxjs/toolkit / react-redux | 2.16.0 / 9.3.1 |
| react-hook-form / @hookform/resolvers | 7.93.0 / 7.0.13 |
| zod | 4.6.7 |
| i18next / react-i18next | 27.2.11 / 18.0.3 |
| leaflet / react-leaflet | 1.9.4 / 5.0.0 |
| qrcode.react | 4.2.0 |
| graphql / graphql-request | 16.15.0 / 7.4.0 |
| class-variance-authority | 0.7.1 |
| clsx / tailwind-merge | 2.1.1 / 3.7.3 |
| lucide-react | 1.89.0 |
| vite / @vitejs/plugin-react | 8.4.2 / 6.3.1 |
| tailwindcss / @tailwindcss/vite | 4.3.5 / 4.3.5 |
| typescript | 5.9.3 |
| eslint / @eslint/js | 10.16.0 / 10.0.1 |
| typescript-eslint | 8.75.0 |
| eslint-plugin-react-hooks / react-refresh | 7.1.1 / 0.5.8 |
| globals | 17.15.0 |
| prettier / prettier-plugin-tailwindcss | 3.10.2 / 0.8.1 |
| vitest | 5.1.2 |
| @testing-library/react | 16.3.3 |
| @testing-library/jest-dom / user-event | 8.0.0 / 14.6.14 |
| jsdom | 31.0.1 |
| @graphql-codegen/* | 8.0.0 / 7.0.1 / 8.0.0 / 7.0.1 |
| openapi-typescript | 7.13.0 |
| @types/react / react-dom / node / leaflet | 19.3.3 / 19.3.0 / 26.6.11 / 1.9.23 |

### Образи Docker

| Образ | Тег |
|---|---|
| .NET SDK (build) | `mcr.microsoft.com/dotnet/sdk:10.0.404-noble` |
| ASP.NET Runtime | `mcr.microsoft.com/dotnet/aspnet:10.0.15-noble` |
| Node (build фронту) | `node:24.18.0-alpine` |
| nginx (unprivileged) | `nginxinc/nginx-unprivileged:1.29.3-alpine` |

> **Чому 10.0.303 у `global.json`, а 10.0.404 в образі?** MCR не публікує
> SDK 10.0.303 як Docker-тег (доступні лише 10.0.4xx і 10.0.1xx). Тому
> `global.json` дозволяє `latestFeature` у межах 10.0.x: локально
> використовується 10.0.303, у Docker — 10.0.404, обидва — .NET 10 LTS.

### GitHub Actions (CI на GitHub)

| Що | Версія | Де |
|---|---|---|
| Runner | `ubuntu-24.04` | усі job у `ci.yml` |
| `actions/checkout` | v7.0.1 (`3d3c42e`) | закріплений за commit SHA |
| `actions/setup-dotnet` | v6.1.0 (`0f4a354`) | SDK — із `global.json` |
| `actions/setup-node` | v7.2.0 (`8fccf15`) | Node — із `.nvmrc` |
| `actions/upload-artifact` | v7.0.2 (`cf430e0`) | результати тестів (TRX) |
| `ghcr.io/gitleaks/gitleaks` | v8.30.1 | сканування секретів у CI |

Повні SHA — у `.github/workflows/ci.yml`; оновлення — окремим PR за правилом нижче.

### Інструменти агентів (не залежності проєкту)

| Пакет | Версія | Де |
|---|---|---|
| `figma-developer-mcp` | 0.13.2 | сервер `figma-api` в особистому конфігу (інструкція — поза репозиторієм) |
| GitHub CLI (`gh`) | 2.108.0 | налаштування репозиторія й PR на GitHub; інструмент машини, ставиться поза репозиторієм |

## Правило оновлення

1. Оновити версію **в одному місці** (`Directory.Packages.props`,
   `frontend/package.json`, `Dockerfile` або `global.json`).
2. Оновити lock-файл: `dotnet restore` або `npm install`.
3. Перевірити: `dotnet build && dotnet test`, `npm ci && npm run lint && npm test && npm run build`.
4. Оновити цей файл і рядок у ADR-0017, якщо змінюється політика.
5. Окремий PR `chore(deps): …` — із поясненням причини (`security`, `bugfix`
   або `feature`).

Ніхто не оновлює версії у своїй фічовій гілці «попутно».
