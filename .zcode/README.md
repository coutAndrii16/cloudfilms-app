# `.zcode/` — агентні ресурси репозиторію

Спільні для команди налаштування агента ZCode. ZCode читає їх автоматично, коли
папку відкрито як робочу область; інструкції — у кореневому `AGENTS.md`.

| Шлях | Що це | Як користуватись |
|---|---|---|
| `commands/review.md` | рев'ю поточних змін (`git diff`) за пріоритетами Blocker → Nit | `/review` або `/review security` |
| `commands/fix-issue.md` | виправити work item: причина → тест, що падає → виправлення → перевірки | `/fix-issue 1234` |
| `agents/code-reviewer.md` | субагент-ревʼюер .NET і React, нічого не редагує | агент викликає сам або на прохання «зроби ревʼю» |
| `agents/security-auditor.md` | субагент-аудитор безпеки (тільки читає) | «перевір на безпеку» |
| `skills/release/SKILL.md` | чекліст релізу `develop → main`, release notes, відкат, smoke | згадати реліз чи деплой |
| `hooks/validate-tool.mjs` | перевірка команд Bash і читання файлів | підключений у `config.json`, див. нижче |
| `config.json` | вмикає hook (`hooks.enabled: true`) | правити лише свідомо |

## Hook: що дозволено агенту

| Рішення | Що | Приклади |
|---|---|---|
| **deny** — заблоковано завжди | руйнівні команди й секрети | `git push --force`, `rm -rf /` або `~`, `dotnet ef database drop`, `npm publish`, `curl \| bash`, читання `.env` і `appsettings.Production.json` |
| **ask** — ZCode запитує підтвердження | рішення, які має приймати людина | `git commit` / `push` / `reset --hard`, міграції EF, `dotnet add package`, `npm install`, `npx <пакет>`, `rm -rf <шлях>` |
| **allow** — без питання | звичайні перевірки | `dotnet build` / `test` / `restore`, `dotnet format --verify-no-changes`, `npm ci` / `run lint` / `test` / `run build`, `npx tsc --noEmit`, `node --check`, smoke-тести плагінів, `git status` / `diff` / `log` |

Усе, чого немає в таблиці, іде звичайним шляхом ZCode (залежно від вибраного режиму дозволів).
Команда з кількох частин (`cd frontend && npm ci && npm test`) дозволяється автоматично,
лише коли дозволена кожна частина.

### Перший запуск: довірити hook-и

ZCode не виконує hook-и проєкту, доки ви їм не довірили (у логу —
`Project hooks are pending workspace trust`). При першому відкритті репозиторію
підтвердіть довіру до hook-ів проєкту у запиті ZCode. Перевірити стан можна командою
`zcode hooks trust review --workspace "<шлях до репозиторію>"`.

### Як вимкнути

`"enabled": false` у `hooks` свого локального `.zcode/config.json` (не комітіть) або
видаліть `config.json` локально. Якщо hook заважає — скажіть Андрію, не правьте мовчки.

## Локальні файли

`.zcode/plans/` і `.zcode/*.local.json` — службові, вони в `.gitignore`.
Особисті налаштування агента — у `~/.zcode/AGENTS.md`, не в репозиторії.
