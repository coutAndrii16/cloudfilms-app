# docs — документи репозиторію CloudFilms

Готові ADR і документація, написані **за шаблоном гуртка** (спрощений MADR зі
слайдів «Засідання №3») і в стилі демо Movies. Джерела рішень:
`decisions/Уточнення_та_рішення_2026-12-04.md`, `decisions/Уточнення_та_рішення_2026-12-06.md`,
`decisions/Уточнення_та_рішення_2026-12-07.md`, `decisions/Уточнення_та_рішення_2026-12-14.md`,
`decisions/Уточнення_та_рішення_2026-12-26.md`, `decisions/Уточнення_та_рішення_2026-12-27.md`,
`decisions/Уточнення_та_рішення_2026-12-28.md`, `decisions/Уточнення_та_рішення_2026-12-29.md`, `PROJECT.md`.

Кожне рішення розкладене за шаблоном Context → Options → Decision →
Consequences. Чернетка ADR-0001 (воронова версія) — у `archive/0001-stack.draft.md`.

## Склад

| Файл | Рішення | Статус |
|---|---|---|
| [adr/0001-stack.md](adr/0001-stack.md) | Стек і модель розгортання (моноліт, VM + PaaS, як Movies) | Accepted |
| [adr/0002-data-access.md](adr/0002-data-access.md) | EF Core 10 основний + Dapper точково; міграції в CI | Accepted |
| [adr/0003-redis.md](adr/0003-redis.md) | Redis: кеш L2 + OTP; контейнер на VM, $0 | Accepted |
| [adr/0004-queue.md](adr/0004-queue.md) | Storage Queue; Kafka відкладено | Accepted |
| [adr/0005-auth.md](adr/0005-auth.md) | Identity + Google + Entra ID; cookie-сесії | Accepted (напрям) |
| [adr/0006-anonymous-booking.md](adr/0006-anonymous-booking.md) | Email-ключ, OTP, квиток QR + код | Accepted |
| [adr/0007-api-graphql.md](adr/0007-api-graphql.md) | GraphQL для SPA, REST для іншого | Accepted |
| [adr/0008-branching-and-environments.md](adr/0008-branching-and-environments.md) | `main` + `develop`, dev і prod | Accepted |
| [adr/0009-logging.md](adr/0009-logging.md) | Логи: stdout + OpenTelemetry → Log Analytics | Accepted |
| [adr/0010-ticket-documents.md](adr/0010-ticket-documents.md) | PDF з QR і пас у гаманець — модуль, не сервіс | Accepted |
| [adr/0011-realtime-signalr.md](adr/0011-realtime-signalr.md) | SignalR для живої схеми місць (після MVP) | Accepted (після MVP) |
| [adr/0012-messaging-rabbitmq.md](adr/0012-messaging-rabbitmq.md) | RabbitMQ для доменних подій; Storage Queue лишається | Accepted (після S14) |
| [adr/0013-grpc-deferred.md](adr/0013-grpc-deferred.md) | gRPC — відкладено до виокремлення сервісу | Deferred |
| [adr/0014-admin-access.md](adr/0014-admin-access.md) | Адмінка: окремий хост, allow-list, Entra ID | Accepted |
| [adr/0015-student-discounts.md](adr/0015-student-discounts.md) | Знижки: домен або PDF, без SheerID | Accepted (напрям) |
| [adr/0016-tmdb-media.md](adr/0016-tmdb-media.md) | Медіа з TMDB: зображення в Blob, трейлер — YouTube-ключ | Accepted |
| [adr/0017-version-pinning.md](adr/0017-version-pinning.md) | Фіксація версій технологій; оновлення — окремим PR | Accepted |
| [adr/0018-public-media-blob.md](adr/0018-public-media-blob.md) | Постери — окремий публічний акаунт медіа, браузер читає з Blob напряму | Accepted |
| [adr/0019-orders-tickets-refunds.md](adr/0019-orders-tickets-refunds.md) | Замовлення → позиції → квиток на місце; повернення по позиціях | Accepted |
| [adr/0020-database-schema.md](adr/0020-database-schema.md) | Схема БД: 9 схем за модулями, міграції хвилями, uk/en парами колонок | **Accepted** |
| [adr/0021-database-access.md](adr/0021-database-access.md) | Доступ до бази: окремі користувачі для Api, Worker і «лише читання», права на рівні схем | **Accepted** |
| [architecture/architecture.md](architecture/architecture.md) | C4 L1/L2, потоки, розгортання, SPOF, розбіжності, відповіді | живий документ |
| [architecture/scheme.md](architecture/scheme.md) | Схема системи простими лініями: хто де живе, постери, Redis, події, квиток, локально/хмара | живий документ |
| [architecture/tmdb-import.md](architecture/tmdb-import.md) | Імпорт з TMDB: черга → Worker → Blob → SQL; віддача постерів; Azurite; хто що робить | живий документ |
| [architecture/redis.md](architecture/redis.md) | Що лежить у Redis: кеш L2, OTP, чому сесії в cookie, поведінка при відмові | живий документ |
| [architecture/messaging.md](architecture/messaging.md) | Storage Queue і RabbitMQ: хто що читає, outbox, схема | живий документ |
| [architecture/data-access.md](architecture/data-access.md) | EF Core і Dapper: хто за що відповідає, правила, приклад | живий документ |
| [architecture/database.md](architecture/database.md) | Схема БД: таблиці, стани, хвилі міграцій, uk/en, NoSQL, доступи | живий документ |
| [architecture/logging.md](architecture/logging.md) | Джерела логів, рівні, зберігання, KQL, алерти | живий документ |
| [architecture/backup.md](architecture/backup.md) | Що бекапимо, як часто, RPO/RTO, репетиція | живий документ |
| [architecture/patterns.md](architecture/patterns.md) | Патерни: що одразу, що коли впремося | живий документ |
| [contract.md](contract.md) | Контракт «код ↔ середовище» (редакція 4) | Proposed |
| [delivery.md](delivery.md) | Гілки, середовища, CI/CD, тест-флоу, міграції, Postman, процес | живий документ |
| [backlog.md](backlog.md) | MVP-беклог: 10 епіків, 34 stories | Proposed |
| [Задачі_до_лютого.md](Задачі_до_лютого.md) | Старі задачі S1–S4, КТ1 і зимова ітерація: стан, що для чого потрібно, `/healthz`, текст для ADO | робочий список |
| [mvp.md](mvp.md) | MVP: мета, межа за точками, склад (23 stories, 98 SP), що не входить, порядок робіт | робочий список |
| [Планування_паралельної_роботи_розробника_та_DevOps.md](Планування_паралельної_роботи_розробника_та_DevOps.md) | План гуртка від 23.11.2026: паралельна робота розробника й DevOps, спринти 1-го семестру | план гуртка |
| [versioning.md](versioning.md) | Фіксація версій технологій | інструкція |
| [decisions/](decisions/) | Журнал рішень сесій (`Уточнення_та_рішення_<дата>.md`): питання, відповіді, правки — пізніший файл уточнює попередній | історія |
| [guidelines/dotnet.md](guidelines/dotnet.md) | Правила .NET/C#: шари, EF і Dapper, конфігурація, логи | керівництво |
| [guidelines/react.md](guidelines/react.md) | Правила React/TypeScript: стан, API, інтерфейс | керівництво |
| [guidelines/testing.md](guidelines/testing.md) | Тестування: xUnit, Vitest, інтеграційні | керівництво |
| [guidelines/api-conventions.md](guidelines/api-conventions.md) | Контракт API: GraphQL + REST | керівництво |
| [guidelines/code-style.md](guidelines/code-style.md) | Загальний стиль коду | керівництво |

## Хронологія впровадження

Щоб історія фіч виглядала правильно, кожен необов'язковий компонент входить у
свій момент — коли для нього з'являється задача.

| Коли | Що входить | Документи |
|---|---|---|
| **S2** 01.12–07.12 | конфігурація з env; JSON-логи в stdout; SIGTERM; compose: SQL + Redis + Azurite; GraphQL-сервер і експорт схеми; міграційний бандл | ADR-0007, 0009, 0016; contract |
| **S3** 08.12–14.12 | 2–3 stories MVP: імпорт фільму з TMDB, сторінка фільму, схема залу; unit-тести з фейками; постери — з публічного Blob | backlog E1–E2; ADR-0018; ADR-0020 (хвиля ① міграцій) |
| **S4** 15.12–21.12 | CI lint → test → build, gitleaks; у ADO: гілки `main` + `develop`, політики | ADR-0008; delivery |
| **КТ1** 22.12 | працює локально, CI зелений. **Не входить:** RabbitMQ, SignalR, gRPC, гаманець, платежі | — |
| **S5–S6** 02.02–15.02 | nginx перед застосунком у compose; домен; хост адмінки з allow-list; проксі WebSocket | ADR-0011, 0014 |
| **S7–S8** 16.02–01.03 | вхід: Identity + OTP + Google + Entra ID; захист адмін-маршрутів (тест 403) | backlog E4 |
| **S9–S10** 02.03–15.03 | Azurite → справжній Storage (два акаунти: медіа й даних); Terraform outputs → контракт; private endpoints | contract §10; ADR-0018 |
| **S13–S14** 30.03–12.04 | Ansible-ролі (nginx, app, redis); міграція в хмару; dev-середовище в Azure | delivery |
| **КТ2** 13.04 (S15) | HTTPS у хмари, CD з відкатом; релізи `develop` → `main` у бойовому режимі; SignalR, якщо бронювання готове | ADR-0008, 0011 |
| **S15–S17** 13.04–03.05 | платежі LiqPay → RabbitMQ (fan-out `booking.paid`) + outbox; PDF замовлення і Google Wallet; повернення; спостережуваність і алерти | ADR-0012, 0010, 0019; logging, messaging |
| **S19** 11.05–17.05 | бекапи й репетиція відновлення; студентські знижки | backup; ADR-0015 |
| **S18 / S20** | gRPC — лише якщо модуль документів виноситься в сервіс (розтяжка) | ADR-0013 |

## Архів

| Файл | Що це |
|---|---|
| [archive/0001-stack.draft.md](archive/0001-stack.draft.md) | Воронова чернетка ADR-0001 (до підтвердження шаблоном). Останній прийнятий варіант — `adr/0001-stack.md`. |

Нові ADR — тільки за шаблоном; статуси: Proposed → Accepted; зміна рішення =
новий ADR, а не правка старого.
