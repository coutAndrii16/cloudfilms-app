# Правила .NET / C#

Рішення: ADR-0001…0004, 0007, [patterns.md](../architecture/patterns.md), [data-access.md](../architecture/data-access.md).

## Шари й модулі

- Залежності лише вниз: `Api`/`Worker` → `Application` + `Infrastructure` → `Application` → `Domain`. `Domain` ні від кого не залежить.
- `Application` — модулі папками (`Booking/`, `Catalog/`, `Tickets/` …); один модуль викликає інший лише через його публічний інтерфейс.
- Зовнішні сервіси — через порти в Application (`ITmdbClient`, `IEmailSender`, `IImportQueue`, `IBlobStore`, `IPaymentGateway`), реалізації — в `Infrastructure`, фейки — у тестах.
- Без MediatR, без generic repository і Unit of Work поверх EF, без singleton-стану — усе через DI.

## Мова

- `PascalCase` для типів, методів і властивостей; `_camelCase` для приватних полів; `I`-префікс інтерфейсів; `Async`-суфікс асинхронних методів.
- Nullable увімкнено, попередження = помилки: без `!` без пояснення, без `#pragma warning disable` без причини.
- Async до кінця: ні `.Result`, ні `.Wait()`, ні `async void` (крім обробників подій); `CancellationToken` проходить крізь усі публічні асинхронні API.
- `record` для незмінних DTO, `sealed` за замовчуванням.

## Ендпоінти й випадки використання

- Резолвер GraphQL і контролер — тонкі: маплять запит у хендлер випадку використання й результат — у відповідь. Логіка — в `Application`/`Domain`.
- Бізнес-відмова («місце вже зайняте») — очікуваний `Result`, не виняток.
- DI через конструктор; реєстрація — лише в composition root (`Program.cs`).

## Дані

- Схему знає лише EF Core; будь-яка зміна — міграція EF. Запис — лише EF (`DbContext` + `SaveChanges` у транзакції).
- Читання — `AsNoTracking()` і проекція в DTO; не повертати сутності EF з API; уникати N+1 (`Include`, проекції, DataLoader у резолверах).
- Dapper — лише читання, лише в класах `*Queries`, лише після профілювання; значення — параметри; той самий connection, що в `DbContext`; кожен запит — під інтеграційним тестом.
- Обробники повідомлень ідемпотентні (доставка щонайменше один раз).
- HTTP до зовнішніх сервісів — через `IHttpClientFactory` з `Microsoft.Extensions.Http.Resilience`.

## Конфігурація й логи

- Конфігурація — лише змінні середовища (контракт §2): `IOptions<T>` + `IValidateOptions<T>`; брак обов'язкової — старт падає з переліком.
- Секрети — User Secrets локально, змінні середовища в контейнері; ніколи в `appsettings*.json` і коді.
- Логи — структуровані шаблони (`LogInformation("User {UserId} created", id)`), JSON у stdout. Не логувати паролі, OTP, токени, повні коди квитків, персональні дані.

## Пакети

- Версії — лише в `Directory.Packages.props`, дерево — у `packages.lock.json`. Новий пакет або оновлення — лише окремим PR із записом у `versioning.md` (ADR-0017): спершу запитай.
