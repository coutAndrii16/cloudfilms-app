# Доставка: гілки, середовища, CI/CD, процес

Рішення — [ADR-0008](adr/0008-branching-and-environments.md). Основа — пайплайн
демо Movies (`pipelines/app.yml` у [movies-app](https://github.com/mykolaichuk/movies-app):
Build → Deploy, відкат при неробочому `/healthz`), додано друге середовище. У репозиторії —
`docs/delivery.md`.

## 1. Гілки

Схема як на слайді про GitFlow, але з нашими правилами: довгоживучі `main` і
`develop`, короткі `feature/*`, реліз — через PR, а не через окрему гілку.

```text
                                         v1.0                                v1.0.1               v1.1
                                            ⑤
main     ●────────────────────────────────●─────────────────────────●───────────●───┬──────────────●───────────►
         │                                │                         │  ⑥        │   │              │
hotfix   │                                │                         └─────●─────┘   │              │
         │                                │④                                        │⑦             │
release  │  (такої гілки у нас немає)     │                                         │              │
         │               ③                │                                         │              │
develop  ●────●─────────────●───●─────────●──────────●─────────●────────────────────●────●─────────●───────────►
              │ ①           │  ②│         │          │         │                         │         │
feature       └───●────●────┘   └────●────┘          └────●────┘                         └────●────┘

            → час · крапка — коміт
            ② CI: автотести на кожному PR   ③ DEV: автодеплой → ручні тести команди   ⑤ PROD: автодеплой → smoke
```

Кожна крапка — коміт. Лінії вниз від `develop` — фічи, вгору — релізи.
На релізі крапки на `main` і `develop` стоять одна над одною: це той самий
коміт, `main` просто просувається до останнього коміту `develop` (ff-only).

| № | Що тут відбувається |
|---|---|
| ① | Гілка `feature/*` або `fix/*` від `develop`: одна задача, живе до 3 днів. |
| ② | PR у `develop`: CI (lint → test → build, контракт API, міграції, gitleaks) і 1 схвалення; squash-merge. Без зеленого CI злиття заблоковане. |
| ③ | Після кожного злиття в `develop` — автоматично DEV: збірка образів, міграції, деплой, smoke. Ручне приймання — на dev. |
| ④ | Реліз: PR `develop` → `main` — ff-only, CI ще раз, апрув, тег `vX.Y.Z`. Йде той самий коміт, що перевірили на dev. |
| ⑤ | Після кожного злиття в `main` — автоматично PROD: міграції, деплой, smoke з Інтернету; `/healthz` не відповів — автовідкат. |
| ⑥ | `hotfix/*`: гілка від `main`, PR у `main` (CI і апрув), новий тег — виправлена версія. |
| ⑦ | Після хотфіксу `main` одразу йде назад у `develop`, щоб наступний реліз не втратив правку. |

Тести — у трьох місцях:

| Де | Які тести | Хто робить | Коли |
|---|---|---|---|
| PR у `develop` або `main` | автоматичні: юніт-тести, інтеграційні, лінт, збірка | CI | на кожен PR; без зеленого злиття заблоковане |
| dev | ручні: сценарії глядача й адміна | команда: Postman і браузер | після кожного злиття в `develop`, перед релізом |
| після деплою на dev і на prod | smoke: застосунок живий і відповідає | автоматично (Newman) | одразу після деплою |

Чим це відрізняється від GitFlow з прикладу:

| У прикладі (GitFlow) | У нас |
|---|---|
| довгоживучі `main` і `develop` | те саме |
| короткі `feature` → `develop` | те саме, але кожне злиття — PR з CI |
| окрема гілка `release` під кожен реліз | немає: реліз — PR `develop` → `main` (ff-only); гілка `release/*` — лише запасний варіант |
| `hotfix` від `main`, назад у `main` і `develop` | те саме |
| теги версій на `main` | те саме: `vX.Y.Z` |
| релізи за розкладом | реліз щотижня |

| Коли доречний | Ціна |
|---|---|
| два середовища: команда перевіряє руками на dev до релізу | другий набір хмарних ресурсів; `develop` може розійтися з `main` — тримаємо маленькі PR, хотфікси ллємо назад одразу, реліз щотижня |

Сам реліз регулярний — щотижня, наприкінці спринту. Гілка `release/*` — запасний
варіант: вона потрібна, лише якщо ручне приймання на dev починає гальмувати
злиття (перевірка довша за день) — докладно в розділі 7:

```text
                         v1.2
main     ●────────────────●─────┬─────────────►
         │ (лише дефекти) ╎     │
release  │    ┌╌╌╌╌●╌╌╌╌╌╌┘     │
         │    ╎                 │
develop  ●────●──────●──────────●─────────────►
```

Правила гілок:

| Гілка | Навіщо | Правила |
|---|---|---|
| `main` | прод | захищена: PR, 1 схвалення, CI зелений, без прямих push |
| `develop` | інтеграція, dev-середовище | захищена так само; у неї завжди можна злити |
| `feature/*`, `fix/*` | одна задача | живе до 3 днів; PR малий; squash-merge |
| `hotfix/*` | термінова правка проді | від `main`, PR у `main`, потім назад у `develop` |
| `release/*` | запасний варіант, коли ручна перевірка гальмує злиття (розділ 7) | від `develop`, у ній тільки правки дефектів, PR у `main` і назад у `develop` |

Коміти — Conventional Commits (`feat:`, `fix:`, `chore:`, `infra:`, `docs:`):
з них збирається changelog. Недописана фіча в `develop` ховається feature flag
(`FEATURES__WALLET_PASS=false`), а не довгою гілкою.

## 2. Середовища

| Середовище | Де | Коли деплоїться | Дані | Хто |
|---|---|---|---|---|
| local | `docker compose` на ПК | вручну | seed-дані | кожен дев |
| dev | 1-й семестр — Multipass-VM на ПК команди (S3); з S14 — маленька VM в Azure з автозупинкою поза робочим часом | автоматично після злиття в `develop` | seed і тестові | Павло |
| prod | App VM в Azure | після апруву PR `develop` → `main` | реальні | Павло |

Для кожного хмарного середовища — свій resource group, Key Vault, база,
env-файл і Terraform state. У dev жодних реальних даних.

## 3. Пайплайн (`pipelines/app.yml`)

```mermaid
flowchart LR
    pr["PR у develop / main"] --> ci["CI: lint → test → build"]
    build["Merge у develop: образи sha-XXXX, push"] --> mig1["Міграції (efbundle)"] --> d1["Деплой dev"] --> smoke1["Smoke (Newman)"]
    rel["PR develop → main (ff) + апрув"] --> mig2["Міграції"] --> d2["Деплой prod"] --> smoke2["Smoke з інтернету"]
    smoke2 -. невдача .-> rb["Автовідкат на попередній тег"]
```

| Стадія | Що | Коли |
|---|---|---|
| **CI** (валідація PR) | `dotnet format --verify-no-changes` + `npm run lint` → `dotnet test` + `npm run test` → `dotnet build` + `npm run build` → `git diff --exit-code docs/api/` (хто змінив API — оновив контракт) → перевірка `HasPendingModelChanges` (модель без міграції = red) → gitleaks, аудит залежностей (S4, S16) | кожен PR |
| **Build** | `docker build` трьох образів, push із тегом `sha-<перші 7 символів коміту>` | merge у `develop`; у `main` — лише якщо такого тега ще немає (хотфікс) |
| **Deploy dev** | міграції → деплой → smoke | автоматично |
| **Deploy prod** | апрув у Environment `cloudfilms-prod` → міграції → деплой → smoke з інтернету (S15) | merge у `main` |

Чому fast-forward: образи збираються на `develop`. Щоб у прод пішов **той
самий** образ, коміт у `main` мусить мати той самий SHA, що вже зібраний.
Тому PR `develop` → `main` завершується як «Rebase and fast-forward»
(налаштовується в політиці гілки), а перед релізом `main` зливається в `develop`.

Інші пайплайни — як у Movies: `infra.yml` (plan → апрув → apply) і
`configure.yml` (dry-run → апрув → apply) — у своїх репозиторіях. Що і де
тестується, включно з ручними перевірками на dev, — розділ 7.

## 4. Деплой і відкат (`scripts/deploy.sh`, за зразком Movies)

1. Агент по SSH виконує на VM `docker compose pull` і `up -d` із тегом із pipeline.
2. `/healthz` на localhost: не 200 — повертаємо попередній тег (автовідкат).
3. Глибока перевірка `/healthz?deep=1`: SQL, Blob, Queue, Redis.
4. Smoke з інтернету: `newman run … --folder smoke`.
5. У реєстрі тримаємо останні 5 тегів для швидкого ручного відкату.

Міграції — **сумісні з попереднім релізом** (expand/contract, вимога S15):
спершу додаємо нове (колонку, таблицю), випускаємо код, і лише наступним
релізом прибираємо старе. Тоді відкат образу ніколи не ламає базу.

## 5. Міграційний ранер: бандл EF Core

Окремий проєкт-ранер не потрібен: його роль виконує **бандл міграцій EF Core** —
самодостатній виконуваний файл, який лише застосовує міграції.

| Крок | Команда | Хто |
|---|---|---|
| Створити міграцію | `dotnet ef migrations add AddStudentVerifications` | дев |
| Зібрати бандл | `dotnet ef migrations bundle --self-contained --runtime linux-x64 --output artifacts/efbundle` | CI |
| Застосувати | `./artifacts/efbundle --connection "$SQL_CONNECTION"` | пайплайн, на агенті |
| Локально | `dotnet ef database update` | дев |

Властивості: не потребує вихідного коду й .NET SDK там, де застосовується;
ідемпотентний — повторний запуск нічого не робить; застосунок прав DDL не має —
мігрує лише ідентичність агента.

## 6. Налаштування в Azure DevOps (чекліст Павла)

- [ ] Репозиторії `cloudfilms-app`, `cloudfilms-infra`, `cloudfilms-configuration` (розділ 8).
- [ ] Політики гілок `main` і `develop`: PR обов'язковий, 1 схвалення, заборона push, валідація збіркою, пов'язаний work item.
- [ ] Обов'язкові ревʼюери за областю — замість CODEOWNERS, якого в Azure DevOps немає: бекенд — Андрій, фронт і дизайн-система — Олексій, схема БД — Олександр, контракт і CI/CD — Павло (таблиця — у шаблоні PR).
- [ ] Шаблон PR `.azuredevops/pull_request_template.md` є в гілці за замовчуванням: Azure DevOps сам підставляє його в опис нового PR.
- [ ] Для PR у `main`: тип злиття «Rebase and fast-forward».
- [ ] Правила гілок `release/*` — лише якщо ручне приймання почне гальмувати злиття (розділ 7).
- [ ] Environments `cloudfilms-dev` (без апруву) і `cloudfilms-prod` (апрув: Андрій).
- [ ] Variable groups `cloudfilms-dev` і `cloudfilms-prod`: тільки не-секрети.
- [ ] Service connection через workload identity federation (без секретів).
- [ ] Пайплайни: `app.yml`, `infra.yml`, `configure.yml`.
- [ ] Iteration paths за спринтами (розділ 9).

### 6.1. GitHub — до переносу в Azure Repos

Рішення 27.12: поки організації в Azure DevOps немає, репозиторій живе на GitHub
(`coutAndrii16/cloudfilms-app`, публічний). Правила ті самі, що вище, — інші засоби.
Налаштовано 27–28.12 через API (GitHub CLI):

| Що | Де на GitHub | Стан |
|---|---|---|
| Гілка за замовчуванням — `develop`; заголовок squash-коміта = заголовок PR; гілки після злиття не видаляються (рішення Андрія 27.12) | Settings → General | ✅ |
| Secret scanning і push protection (безкоштовно для публічних репозиторіїв) | Settings → Code security | ✅ |
| Ruleset `develop`: без прямих push і force push, видалення заборонене, PR обов'язковий, перевірки CI обов'язкові (`dotnet`, `frontend`, `docker`, `gitleaks`), лінійна історія, злиття лише squash | Rules → Rulesets | ✅ |
| Ruleset `main`: те саме, але злиття — merge commit (див. нижче) | Rules → Rulesets | ✅ |
| Ruleset `release/*` і `hotfix/*`: без force push. Гілки заздалегідь не створюють — їх відгалужують під час релізу (`release/X.Y.Z` від `develop`) чи хотфіксу (`hotfix/X.Y.Z` від `main`) | Rules → Rulesets | ✅ |
| Ruleset тегів `v*`: тег не можна пересунути на інший коміт чи видалити; створювати нові теги — можна | Rules → Rulesets | ✅ |
| 1 схвалення і ревʼю від Code Owners — після того, як команда стане collaborators (зараз схвалень 0: в репозиторії один учасник) | ruleset; Settings → Collaborators | ⬜ |
| CI: lint → test → build, збірка образів без push, gitleaks | `.github/workflows/ci.yml` | ✅ |
| Шаблон PR і CODEOWNERS | `.github/pull_request_template.md`, `.github/CODEOWNERS` | ✅ |
| Dependabot: безпекові оновлення й щотижневі PR `chore(deps): …` за ADR-0017 | Settings → Code security; `.github/dependabot.yml` | ✅ |
| Сповіщення в Teams — розділ 6.2 | workflow готовий; канал, потік у Teams і секрет — не зроблено | ⬜ |

Відмінність від Azure DevOps — злиття `develop` → `main`. На GitHub немає
«Rebase and fast-forward», а «Rebase and merge» переписує SHA, тож після кожного
релізу `develop` розходився б із `main`. Тому на GitHub реліз завершується merge
commit: історія `main` нелінійна, але коміти `develop` лишаються його предками, і
образ `sha-<7>` з `develop` — той самий (розділ 3). В Azure Repos для `main`
перемкнути на «Rebase and fast-forward».
Після переносу: політики гілок і обовʼязкові ревʼюери замість ruleset і CODEOWNERS,
`pipelines/app.yml` замість Actions.

Слайд GitFlow гуртка (розділ 1) на GitHub виглядає так: `feature/*` і `fix/*` —
вільні гілки від `develop`, PR у `develop` (squash); реліз — PR `develop` → `main`
(merge commit) і тег `vX.Y.Z`; `hotfix/*` — гілка від `main`, PR у `main` (merge
commit), тег, потім PR назад у `develop` (squash). Гілку `release/*` відгалужують
від `develop` лише за запасним варіантом розділу 1 — правила на неї вже поширені.

### 6.2. Сповіщення в Teams

За зразком гуртка (засідання №6): подія → JSON → секретна адреса вебхуку
застосунку Workflows у Teams. Підписуємось лише на те, що потребує дії або
корисно знати команді: новий PR зі змінами у `frontend/` (потрібне ревʼю — рішення
Андрія 27.12: бекенд-PR він зливає сам), CI впав (потрібне виправлення), PR злито
(шматок роботи зроблено). Кожен коміт — шум, його не надсилаємо.

| Крок | Хто | Стан |
|---|---|---|
| Канал проєкту в Teams команди гуртка | Павло | ⬜ |
| Потік у Teams: Workflows → шаблон із тригером «When a Teams webhook request is received»; Who can trigger — **Anyone**; дія «Post message in a chat or channel» → Flow bot → канал; у полі Message — вираз `triggerBody()?['detailedMessage']?['html']` | Андрій | ⬜ |
| Адреса вебхуку — секрет репозиторія `TEAMS_WEBHOOK_URL` (Settings → Secrets and variables → Actions). Адреса містить підпис і є секретом: в чат і репозиторій її не пишуть; засвітилась — потік перестворюють | Андрій | ⬜ |
| Події GitHub надсилає `.github/workflows/notify-teams.yml` у форматі `{"detailedMessage": {"html": …}}`; без секрета нічого не надсилає | код | ✅ |

Після переносу в Azure Repos потік у Teams лишається, змінюється лише відправник:
service hooks → **Web Hooks** → та сама адреса — «Pull request created», «Build completed»
(статус Failed), «Pull request merge attempted» (Succeeded), як у демо гуртка.

## 7. Тестування

Тести — до гілки `develop`, а не після: PR не зіллється без зеленого CI.
`dev` — не гілка для тестів, а середовище, куди автоматично деплоїться те,
що вже злилося; ручні перевірки робляться там.

| Що | Де | Хто |
|---|---|---|
| Лінт, формат, юніт-тести, збірка | CI на кожен PR (у `develop` і в `main`) | автоматично; без зеленого злиття заблоковане |
| Перевірка свого крока перед PR | локально, на ПК розробника | дев |
| Інтеграційні (`WebApplicationFactory` + SQL і Azurite) | той самий CI | автоматично |
| Smoke після деплою | Newman на dev і на prod | автоматично |
| Ручне приймання: сцени глядача й адміна | dev-середовище: Postman-колекція + браузер | Андрій, фронт |
| Реліз | PR `develop` → `main`: CI + апрув | Андрій апрувує |

Окрема гілка для тестування поки не потрібна: недописані фічі ховаються
feature flags, тож `develop` завжди готовий до перевірки. Якщо ручне
приймання почне гальмувати злиття (перевірка триває більше дня) — від
`develop` відгалужується `release/*`: у ній лише правки дефектів, потім PR
у `main` (ff) і назад у `develop`.

### Postman

| Рівень | Інструмент | Де живе |
|---|---|---|
| Юніт-тести | xUnit / Vitest, без живих сервісів | `tests/` |
| Інтеграційні | `WebApplicationFactory` + Azurite і SQL у CI | `tests/` |
| Ручна перевірка REST і GraphQL | Postman (вміє і GraphQL-запити) | `tests/api/cloudfilms.postman_collection.json` + environments `dev`, `prod` |
| Smoke після деплою | Newman — та сама колекція, папка `smoke` | стадія Deploy |

REST-частину колекції імпортуємо з `docs/api/openapi.yaml`; у environment-файлах
секретів немає.

## 8. Репозиторії і шляхи в них

Як у Movies — три репозиторії за шаром відповідальності:

| Репозиторій | Відповідає на питання | Розкладка |
|---|---|---|
| `cloudfilms-app` | що робить застосунок | нижче |
| `cloudfilms-infra` | що існує в Azure | `bootstrap/`, `stack/`, `pipelines/` — шаблон Movies |
| `cloudfilms-configuration` | як налаштована кожна VM | `roles/`, `inventories/dev`, `inventories/prod`, `pipelines/` |

`cloudfilms-app` — цей репозиторій: у ньому також документи.

```text
cloudfilms-app/
├── CloudFilms.slnx
├── Directory.Build.props          # спільні налаштування всіх проєктів
├── Directory.Packages.props       # версії пакетів в одному місці
├── src/
│   ├── CloudFilms.Api/
│   ├── CloudFilms.Worker/
│   ├── CloudFilms.Application/    # модулі папками: Booking/, Catalog/, Tickets/ …
│   ├── CloudFilms.Domain/
│   └── CloudFilms.Infrastructure/ # Persistence/, Blob/, Queues/, Redis/, Tmdb/, Email/
├── frontend/
├── tests/
├── docs/                          # adr/, architecture/, decisions/, api/, contract.md, delivery.md
├── pipelines/app.yml
├── scripts/                       # deploy.sh, check-contract.sh, azurite-init.sh
├── compose.yaml
├── .env.example
├── .azuredevops/pull_request_template.md  # шаблон опису PR
├── .github/                      # CI, сповіщення в Teams, Dependabot, шаблон PR, CODEOWNERS (GitHub)
└── .zcode/                       # команди, субагенти, skill і hook агента ZCode
```

Правила шляхів:

- у `.csproj` — лише відносні посилання, без абсолютних;
- скрипти беруть корінь репозиторію від власного місця (`git rev-parse --show-toplevel`), а не `D:\…`;
- регістр букв збігається з іменами класів: контейнери Linux чутливі до регістру;
- версії пакетів — лише в `Directory.Packages.props`.

Шляхи URL (контракт — [contract.md](contract.md), розділ 8): `/graphql`,
`/admin/graphql`, `/auth/*`, `/api/webhooks/*`, `/api/files/*`,
`/hubs/seats`, `/healthz`. Постери серед URL-шляхів застосунку немає: браузер
читає їх з акаунту медіа напряму (ADR-0018).

## 9. Процес: Scrum-lite і беклог

Agile — набір цінностей і принципів, Scrum — один із фреймворків, що їх
реалізує. Для чотирьох людей із тижневим ритмом гуртка досить **Scrum-lite**:

| Подія | Як у нас |
|---|---|
| Sprint | тиждень гуртка (S2…S20), ціль — з плану |
| Planning | 30 хв: беремо з беклогу стільки, що реально закриємо |
| Daily | асинхронно в Teams двічі на тиждень: що зробив, що заважає |
| Review | засідання гуртка |
| Retrospective | 10 хв у п'ятницю: що змінити наступного тижня |

**Усі задачі наперед не пишемо.** Плануємо хвилями: епіки — на весь проєкт
(грубо, вони змінюються), stories — детально лише на найближчі 1–2 спринти
(критерії приймання й оцінка), задачі — розбивка всередині спринта до одного
дня. Чому: stories на три місяці вперед все одно переписуються, а виглядають
точнішими, ніж є.

У Boards: **Iteration path** = спринт (`CloudFilms\S3`), **Area path** = частина
системи (`CloudFilms\Api`, `CloudFilms\Frontend`, `CloudFilms\Infra`): одне
відповідає на «коли», друге на «де». Беклог — у [backlog.md](backlog.md),
Done — за DoD гуртка.
