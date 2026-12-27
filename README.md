# CloudFilms — репозиторій застосунку й документів

CloudFilms — вебсистема бронювання квитків у кінотеатр (гурток
«DevOps/DevSecOps Practices», Житомирська політехніка). Тут — застосунок,
документи, рішення й беклог. Про сам проєкт — `PROJECT.md`.

## Почати роботу

```bash
git clone https://github.com/coutAndrii16/cloudfilms-app.git
```

1. Відкрийте папку в ZCode. Агент сам прочитає `AGENTS.md` — це спільний
   контекст для всіх, хто працює з проєктом.
2. Перевірте, що локальні тести проходять (потрібні .NET SDK 10 і Node.js 24):

   ```bash
   dotnet test CloudFilms.slnx
   cd frontend && npm ci && npm test && cd ..
   ```

3. Локальні секрети (рядок підключення до БД, пароль Redis, ключ TMDB) —
   у User Secrets, поза репозиторієм:

   ```bash
   dotnet user-secrets --project src/CloudFilms.Api set "SQL_CONNECTION_STRING" "..."
   dotnet user-secrets --project src/CloudFilms.Api set "REDIS_PASSWORD" "..."
   ```

4. Зміни — через PR у `develop`: гілка `feature/*`, зелений CI, схвалення.
   Правила гілок і шаблон PR — у `docs/delivery.md`.

## Розкладка репозиторію

Цей репозиторій — `cloudfilms-app`: один git для застосунку й документів.

```text
cloudfilms-app/
├── src/, frontend/, tests/   застосунок
├── docs/                     ADR, архітектура, API, контракт, delivery, інструкції
└── .github/                  CI, шаблон PR, власники коду
```

Інфраструктура й конфігурація — окремі репозиторії `cloudfilms-infra` і
`cloudfilms-configuration`, поза цією папкою. Повна розкладка й правила шляхів —
у `PROJECT.md`, розділ «Репозиторії», і `docs/delivery.md` §8.

## Що тут лежить

| Шлях | Що це |
|---|---|
| `PROJECT.md` | короткий опис проєкту, архітектурні рішення, план спринтів |
| `src/`, `frontend/`, `tests/` | застосунок |
| `docs/` | ADR, архітектура, контракт «код ↔ середовище», delivery, беклог, guidelines |
| `docs/decisions/` | журнал рішень команди — `Уточнення_та_рішення_<дата>.md` |
| `.github/` | CI на GitHub Actions, сповіщення в Teams, Dependabot, шаблон PR, CODEOWNERS |
| `.zcode/` | агентні ресурси: команди `/review`, `/fix-issue`, субагенти, skill `release`, hook перевірки команд |

## Версії

Усі версії зафіксовані точно і не оновлюються «на ходу»:
`global.json` (SDK), `Directory.Packages.props` (NuGet, разом із lock-файлами),
`frontend/package.json` + `package-lock.json` (npm, без `^`/`~`),
`Dockerfile` (точні теги образів), `.github/workflows/ci.yml` (Actions за commit SHA).
Реєстр і правило оновлення — `docs/versioning.md` (ADR-0017).

## Як оновлювати

- Перед роботою — `git pull`; після зміни — коміт і push, щоб у всіх була
  актуальна версія.
- Коміти — Conventional Commits (`docs:`, `feat:`, `fix:`, `chore:`),
  як у `docs/delivery.md`.
- Ключі й токени в репозиторій не комітять.
