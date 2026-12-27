# CloudFilms — репозиторій застосунку й документів

CloudFilms — вебсистема бронювання квитків у кінотеатр (гурток
«DevOps/DevSecOps Practices», Житомирська політехніка). Тут — застосунок,
документи, рішення, беклог і дизайн-система з плагінами Figma.
Про сам проєкт — `PROJECT.md`.

## Почати роботу

```bash
git clone <URL репозиторію>
```

1. Відкрийте папку в ZCode. Агент сам прочитає `AGENTS.md` — це спільний
   контекст для всіх, хто працює з проєктом.
2. Для роботи з Figma налаштуйте MCP-сервери за інструкцією `docs/figma-mcp.md`.
3. Перевірте, що локальні тести проходять (потрібні .NET SDK 10 і Node.js 24):

   ```bash
   dotnet test CloudFilms.slnx
   cd frontend && npm ci && npm test && cd ..
   node ZCode/smoke/smoke-all.js
   ```

4. Локальні секрети (рядок підключення до БД, пароль Redis, ключ TMDB) —
   у User Secrets, поза репозиторієм:

   ```bash
   dotnet user-secrets --project src/CloudFilms.Api set "SQL_CONNECTION_STRING" "..."
   dotnet user-secrets --project src/CloudFilms.Api set "REDIS_PASSWORD" "..."
   ```

## Розкладка репозиторію

Цей репозиторій — `cloudfilms-app`: один git для застосунку й документів.

```text
cloudfilms-app/
├── src/, frontend/, tests/   застосунок
├── docs/                     ADR, архітектура, API, контракт, delivery, інструкції
└── specs/, ZCode/            дизайн-система: вимоги й плагіни Figma
```

Інфраструктура й конфігурація — окремі репозиторії `cloudfilms-infra` і
`cloudfilms-configuration`, поза цією папкою. Повна розкладка й правила шляхів —
у `PROJECT.md`, розділ «Репозиторії», і `docs/delivery.md` §8.

## Що тут лежить

| Шлях | Що це |
|---|---|
| `PROJECT.md` | короткий опис проєкту, архітектурні рішення, план спринтів |
| `src/`, `frontend/`, `tests/` | застосунок |
| `docs/decisions/` | журнал рішень команди — `Уточнення_та_рішення_<дата>.md` |
| `specs/` | вимоги дизайн-системи й плагінів — єдине джерело істини для реалізації |
| `docs/` | ADR, архітектура, контракт «код ↔ середовище», delivery, беклог, guidelines |
| `.zcode/` | агентні ресурси: команди `/review`, `/fix-issue`, субагенти, skill `release`, hook перевірки команд |
| `ZCode/` | плагіни Figma 00–09, smoke-тести, робочі витяги з PDF |
| `usefullTools/` | методичка з плагінів, експорт дизайн-токенів (`Figma's/`) |

## Версії

Усі версії зафіксовані точно і не оновлюються «на ходу»:
`global.json` (SDK), `Directory.Packages.props` (NuGet, разом із lock-файлами),
`frontend/package.json` + `package-lock.json` (npm, без `^`/`~`),
`Dockerfile` (точні теги образів). Реєстр і правило оновлення — `docs/versioning.md`
(ADR-0017).

## Як оновлювати

- Перед роботою — `git pull`; після зміни — коміт і push, щоб у всіх була
  актуальна версія.
- Коміти — Conventional Commits (`docs:`, `feat:`, `fix:`, `chore:`),
  як у `docs/delivery.md`.
- Ключі й токени в репозиторій не комітять.
