# CloudFilms — інструкція для агентів

Цей репозиторій — `cloudfilms-app`: застосунок, документи й журнал рішень в одному git.
Інфраструктура (`cloudfilms-infra`) і конфігурація (`cloudfilms-configuration`) — окремі
репозиторії, розкладка в `docs/delivery.md` §8.

Проєкт: вебсистема бронювання квитків у кінотеатр, cloud-native в Azure.
Гурток «DevOps/DevSecOps Practices», Житомирська політехніка.
Мова спілкування й документів — українська; ідентифікатори в коді — англійською.

## З чого почати

| Потрібно | Де шукати |
|---|---|
| Огляд, стек, репозиторії, план спринтів | `PROJECT.md` |
| Останні рішення | `docs/decisions/Уточнення_та_рішення_<дата>.md` — пізніший файл уточнює попередній |
| ADR, архітектура, контракт, беклог | `docs/README.md` — склад і хронологія впровадження |
| Як писати код | `docs/guidelines/` — за областю (правило 9) |
| Версії технологій і правило оновлення | `docs/versioning.md`, ADR-0017 |
| Гілки, PR і CI на GitHub | `docs/delivery.md` §1, §6.1 |

## Розкладка

- `src/CloudFilms.Api` — GraphQL (`/graphql`, `/admin/graphql`), REST (`/healthz`, `/auth/*`, вебхуки, файли), composition root.
- `src/CloudFilms.Worker` — `BackgroundService`-и (TmdbImport, таймери).
- `src/CloudFilms.Application` — випадки використання; модулі папками (`Booking/`, `Catalog/`, `Tickets/` …).
- `src/CloudFilms.Domain` — сутності й доменна логіка, без залежностей від інших шарів.
- `src/CloudFilms.Infrastructure` — EF Core, Blob, Queues, Redis, Tmdb, Email.
- `frontend/` — React 19 + TypeScript (Vite), SPA глядача й адміна.
- `tests/` — xUnit (`tests/CloudFilms.Api.Tests`), Postman-колекція `tests/api/`.
- `docs/` — ADR, архітектура, контракт, delivery, беклог, guidelines.
- Рішення: `CloudFilms.slnx`; `Directory.Build.props`, `Directory.Packages.props`, `global.json`, `.config/dotnet-tools.json`.
- `.github/` — CI (`workflows/ci.yml`), шаблон PR (`pull_request_template.md`), власники коду (`CODEOWNERS`).

## Команди

| Дія | Команда |
|---|---|
| .NET | `dotnet build CloudFilms.slnx -c Release` · `dotnet test CloudFilms.slnx -c Release` · `dotnet format --verify-no-changes` |
| Фронтенд | `cd frontend && npm ci && npm run lint && npm test && npm run build` |
| Локально | `dotnet run --project src/CloudFilms.Api` → `http://localhost:8080/healthz` |

## Правила

1. **Рішення не вигадувати.** Якщо питання вже вирішене в ADR або
   `docs/decisions/Уточнення_та_рішення_*.md` — діяти за ним. Зміна рішення = новий ADR за
   шаблоном наявних (`docs/adr/`), статус Proposed → Accepted, а не правка старого.
2. **Дизайн-система — поза репозиторієм** (рішення 27.12): `specs/`, `ZCode/`,
   `usefullTools/`, `design.md` і `docs/figma-mcp.md` не комітити — вони лишаються
   локально; повернемо, коли знадобляться.
3. **Питання стилю, кольорів, структури — зупинитись і запитати, не вгадувати**;
   спершу план, потім робота.
4. **Куди писати.** Код застосунку — `src/`, `frontend/`, `tests/`; документи —
   `docs/`; рішення сесії — новий файл у
   `docs/decisions/`: `Уточнення_та_рішення_<дата>.md`.
   Розкладка — `docs/delivery.md` §8. Поза репозиторієм — лише локально, не
   комітити (є в `.gitignore`): `CloudFilms.pdf`, `Presentations/`, `samples/`
   і все, що належить дизайну (правило 2). Зона Павла:
   `compose.yaml`, `.env.example`, `pipelines/app.yml`, `scripts/*`, nginx на VM.
5. **Шляхи відносні** — без локальних шляхів на кшталт `D:\…`.
6. **Без секретів.** Ключі й токени — лише в особистому конфігу або
   User Secrets (`dotnet user-secrets`), ніколи в репозиторій; не виводити їх у чат.
7. **Версії не оновлювати.** Усі залежності зафіксовані точно (`Directory.Packages.props`,
   `packages.lock.json`, `package.json`, `Dockerfile`). Оновлення чи новий пакет —
   тільки окремим PR із правкою `docs/versioning.md` (ADR-0017), після запиту.
8. **Не прикидатися.** Не вийшла перевірка (наприклад, немає демона Docker) —
   сказати прямо, а не звітувати про успіх.
9. **Правила коду — за областю.** Перед першою правкою в області прочитай файл і дотримуйся його:

   | Пишеш | Прочитай |
   |---|---|
   | C# (`.cs`, `.csproj`) | `docs/guidelines/dotnet.md` |
   | `frontend/` (`.ts`, `.tsx`) | `docs/guidelines/react.md` |
   | тести | `docs/guidelines/testing.md` |
   | API (GraphQL, REST) | `docs/guidelines/api-conventions.md` |
   | будь-що | `docs/guidelines/code-style.md` |

10. **Як працювати.** Малі кроки; для нетривіальної задачі — спершу короткий нумерований план.
    Прочитай наявний код і слідуй його патернам; найменша зміна, яка розв'язує задачу,
    без стороннього рефакторингу. Не вигадувати API, пакети й шляхи — перевірити, що вони
    існують. Після кожної зміни — build + тести + lint; виправити падіння до слів «готово».
    Якщо вимога неоднозначна — поставити одне коротке запитання, а не вгадувати.
    Git-операції (commit, push, гілка, злиття, тег) — лише коли користувач просить.
    Коміти — Conventional Commits (`docs/delivery.md` §1).
11. **Агентні ресурси (`.zcode/`, спільні для команди):** `/review` — ревʼю поточних змін;
    `/fix-issue <id>` — виправити work item; субагенти `code-reviewer` і `security-auditor`
    (тільки читають); skill `release` — чекліст релізу. Hook `.zcode/hooks/validate-tool.mjs`
    блокує руйнівні команди й читання секретів, а для commit/push/міграцій/зміни пакетів
    вимагає підтвердження.

## Перевірка перед видачею

```bash
# .NET
dotnet build CloudFilms.slnx -c Release
dotnet test CloudFilms.slnx -c Release
dotnet format --verify-no-changes

# Фронтенд
cd frontend && npm ci && npm run lint && npm test && npm run build
```

CI (`.github/workflows/ci.yml`) запускає ті самі перевірки на кожен PR і push у `main` чи `develop`.
