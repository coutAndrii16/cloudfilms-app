# CloudFilms — інструкція для агентів

Цей репозиторій — `cloudfilms-app`: застосунок, документи, журнал рішень, вимоги
дизайн-системи й плагіни Figma в одному git. Інфраструктура (`cloudfilms-infra`)
і конфігурація (`cloudfilms-configuration`) — окремі репозиторії, розкладка в
`docs/delivery.md` §8.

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
| Вимоги дизайн-системи й плагінів | `specs/README.md`, далі `specs/01…04` |
| Плагіни Figma, smoke-тести, статуси | `ZCode/README.md`, `ZCode/plugins/README.md` |
| Робота з Figma через MCP | `docs/figma-mcp.md` |
| Версії технологій і правило оновлення | `docs/versioning.md`, ADR-0017 |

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

## Команди

| Дія | Команда |
|---|---|
| .NET | `dotnet build CloudFilms.slnx -c Release` · `dotnet test CloudFilms.slnx -c Release` · `dotnet format --verify-no-changes` |
| Фронтенд | `cd frontend && npm ci && npm run lint && npm test && npm run build` |
| Локально | `dotnet run --project src/CloudFilms.Api` → `http://localhost:8080/healthz` |
| Плагіни Figma | `node --check ZCode/plugins/<nn>-<name>/code.js` · `node ZCode/smoke/smoke-all.js` · `node ZCode/plugins/tools/contrast-audit.mjs` |

## Правила

1. **Рішення не вигадувати.** Якщо питання вже вирішене в ADR або
   `docs/decisions/Уточнення_та_рішення_*.md` — діяти за ним. Зміна рішення = новий ADR за
   шаблоном наявних (`docs/adr/`), статус Proposed → Accepted, а не правка старого.
2. **Spec раніше коду.** Плагіни робляться строго за `specs/`. Якщо вимога
   змінюється — спершу правиться spec, потім код.
3. **Питання стилю, кольорів, структури — зупинитись і запитати, не вгадувати**;
   спершу план, потім робота (`design.md`, «Правила роботи»).
4. **Куди писати.** Код застосунку — `src/`, `frontend/`, `tests/`; документи —
   `docs/`, `specs/`; рішення сесії — новий файл у
   `docs/decisions/`: `Уточнення_та_рішення_<дата>.md`; плагіни Figma, їхні тести й інструменти —
   `ZCode/`. Розкладка — `docs/delivery.md` §8. Поза репозиторієм — лише локально, не
   комітити (є в `.gitignore`): `CloudFilms.pdf`, `Presentations/`, `usefullTools/*.pdf`,
   `samples/`. Зона Павла:
   `compose.yaml`, `.env.example`, `pipelines/app.yml`, `scripts/*`, nginx на VM.
5. **Шляхи відносні** — без локальних шляхів на кшталт `D:\…`.
6. **Без секретів.** Ключі й токени — лише в особистому конфігу або
   User Secrets (`dotnet user-secrets`), ніколи в репозиторій; не виводити їх у чат.
7. **Версії не оновлювати.** Усі залежності зафіксовані точно (`Directory.Packages.props`,
   `packages.lock.json`, `package.json`, `Dockerfile`). Оновлення чи новий пакет —
   тільки окремим PR із правкою `docs/versioning.md` (ADR-0017), після запиту.
8. **Не прикидатися.** Не вийшла перевірка (наприклад, немає Figma MCP чи демона Docker) —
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
11. **Агентні ресурси (`.zcode/`, спільні для команди):** `/review` — рев'ю поточних змін;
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

# Плагіни Figma
node --check ZCode/plugins/<nn>-<name>/code.js   # VER-01
node ZCode/smoke/smoke-all.js                    # smoke пайплайна на стабі figma API
node ZCode/plugins/tools/contrast-audit.mjs      # VER-03, гейт WCAG AA, exit 1 = не видавати
```

Повний перелік для плагінів — `specs/04-verification.md`: VER-01…05 обов'язкові, VER-06…11 —
у Figma через MCP після запуску плагіна користувачем. Після завершення плагіна
оновити статус у `ZCode/plugins/README.md` і `specs/03-plugins.md` §2.
