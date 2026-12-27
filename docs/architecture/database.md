# Схема бази даних: що, де і навіщо

Рішення — [ADR-0020](../adr/0020-database-schema.md) (схема) і
[ADR-0021](../adr/0021-database-access.md) (доступи). Обидва Proposed: чекають
підтвердження Андрія (ADR-0021 — ще й Павла). Чернетка з `CloudFilms.pdf`
(с. 4–31) замінюється цим документом. Після реалізації джерело правди —
ентіті й міграції EF Core ([data-access.md](data-access.md)).

## 1. Коротка відповідь

- Усі транзакційні дані — в одній базі Azure SQL, розділеній на 9 схем за
  модулями: `auth`, `catalog`, `cinema`, `orders`, `bar`, `loyalty`, `support`,
  `audit`, `outbox` — 38 таблиць.
- До КТ1 потрібні 16 з них; решта приходять хвилями разом зі своїми stories.
- NoSQL-сховища (Redis, Queue, Blob) — не база даних: у них лише те, що можна
  втратити або відтворити.
- Uk/en — парами колонок `…Uk` / `…En`; сортування — українською колацією.
- Кожен процес ходить у базу під своїм користувачем: Api, Worker і «лише
  читання» мають різні права; схему міняє тільки агент.

## 2. Куди потрапляють дані: SQL чи NoSQL

| Дані | Де | Чому |
|---|---|---|
| Каталог, сеанси, замовлення, квитки, платежі, користувачі, верифікації, аудит, події outbox | **Azure SQL** (єдина база) | транзакції, зовнішні ключі, джерело правди |
| Кеш читань: стрічка, сторінка фільму, кінотеатри, схема залу без стану, правила цін | **Redis**, TTL 5–10 хв | відтворювані з SQL — [redis.md](redis.md) |
| Одноразові коди OTP | **Redis**, TTL 600 с | тимчасові й чутливі |
| Завдання імпорту `{"tmdbId": 8121, "kind": "movie"}` | **Storage Queue** `tmdb-import` | ретраї, отруйні повідомлення |
| Постери, мініатюри, фони | **Blob медіа** (публічний акаунт) | відтворювані з TMDB — ADR-0018 |
| PDF квитків, студентські документи | **Blob даних** (приватний акаунт) | великі файли |
| Стан імпорту (`Queued → Processing → Ready / Failed`) | **Azure SQL**, `catalog.ImportJobs` | має пережити перезапуск Worker-а й бути видимим адміну |

Правило: у NoSQL-сховище потрапляє лише те, що можна втратити або відтворити.
Azure Table для лічильників, як у Movies (`src/counters.js`), не потрібен:
рейтинг у нас має обмеження «одна оцінка на користувача», тому живе в SQL.

Безпека NoSQL-сховищ:

- Redis: пароль із Key Vault, порт не публікується, persistence off; у ключах
  OTP є email — не логувати ключі; з'явиться persistence — хешувати email у ключі.
- Queue: у повідомленні лише id, без персональних даних і секретів; TTL 7 днів.
- Blob медіа: тільки те, що можна показати всім; пише лише Worker.
- Blob даних: private endpoint, без SAS і ключів; PDF квитка віддає Api за
  токеном із листа.

## 3. Схеми й модулі

| Схема | Що всередині | Пише |
|---|---|---|
| `auth` | користувачі Identity, їхні входи й токени, адміни Entra ID | Api |
| `catalog` | завдання імпорту, фільми, теги, вішліст, відгуки | Api; Worker — імпорт |
| `cinema` | кінотеатри, зали, типи місць, місця, сеанси | Api |
| `orders` | замовлення, позиції, квитки, бар у замовленні, платежі, повернення | Api; Worker — холди, документи, повернення |
| `bar` | асортимент бару й ціни по кінотеатрах | Api |
| `loyalty` | сезонні підписки, акції, студентські верифікації | Api |
| `support` | FAQ, статичні сторінки, чати підтримки | Api |
| `audit` | дії адміна | Api, Worker — лише додавати |
| `outbox` | події, які чекають публікації | Api пише, Worker розсилає |

Права даються на схему, тож нова таблиця успадковує їх; межа між модулями
видима в самій базі.

## 4. Українська та англійська

- Контент двома мовами — парами колонок: `TitleUk` / `TitleEn`. Мови рівно дві,
  обидві потрібні на кожному екрані; таблиця перекладів дала б JOIN заради нічого.
- Обидві `NOT NULL` — де джерело завжди має обидві мови (назви фільмів, міста,
  адреси, назви залів і товарів). `…En` може бути NULL — де перекладу може не
  бути (описи, режисер, актори, англійський постер).
- Uk — базова: `…En` NULL → застосунок віддає `…Uk`.
- Не перекладаються: імена людей, відгуки й повідомлення користувачів, коди,
  slug, статуси (англійські константи; переклад — на фронті).
- Мова користувача — `auth.Users.PreferredLang`; мова гостьового замовлення —
  `orders.Orders.Locale`, щоб PDF і листи прийшли тією самою мовою.
- Застосунок віддає обидві колонки пари, вибір мови — на фронті: перемикання
  миттєве, без нового запиту, кеш не залежить від мови (наслідок для контракту
  GraphQL, ADR-0007).
- Усі текстові колонки — `NVARCHAR` / `NCHAR`.
- **Колація `Ukrainian_CI_AS` при створенні бази.** Стандартна сортує кирилицю
  за кодами, і Є, І, Ї, Ґ стоять перед А; українська дає алфавітний порядок у
  `ORDER BY TitleUk`. `CI` — email, slug і коди не залежать від регістру. У
  Azure SQL Database колація задається лише при створенні бази
  (`ALTER DATABASE … COLLATE` не підтримується) — рішення для Terraform ⬜
  (Павло) до створення першої бази. Локальний контейнер — та сама колація через
  `MSSQL_COLLATION`; перевірити при налаштуванні compose. Джерела:
  [Set or change the database collation](https://learn.microsoft.com/en-us/sql/relational-databases/collations/set-or-change-the-database-collation),
  [Collation and Unicode Support](https://learn.microsoft.com/en-us/sql/relational-databases/collations/collation-and-unicode-support).
- Якщо мов стане більше двох, пари колонок замінюють таблицями перекладів:
  `FilmTranslations` (`FilmId`, `Lang`, `Title`, `Description`, …), первинний
  ключ (`FilmId`, `Lang`), рядок базової мови обов'язковий, для решти —
  fallback до нього. Це перенесення даних «колонки → рядки», зв'язки не
  міняються. Тепер не робимо: для двох мов пари дешевші. Тексти інтерфейсу в
  базі не живуть узагалі — i18n на фронті (uk — базова, en — друга; рішення D-6).

## 5. Таблиці

Позначки: ① хвиля 1 (КТ1), ② хвиля 2 (до КТ2), ③ хвиля 3 (після S14),
④ хвиля 4 (demo day). Спільні правила: `Id` — сурогатний ключ (`INT` для
довідників, `BIGINT` для того, що росте); час — `DATETIMEOFFSET(0)`, UTC;
`CreatedAt` завжди, `UpdatedAt` NULL; гроші — `DECIMAL(10,2)`; довідники не
видаляють, а вимикають (`IsActive`); фінансові записи й аудит не видаляють
ніколи; стан — рядок з `CHECK`.

Чому `BIGINT`, а не GUID: `BIGINT` — до 9,2 × 10¹⁸ рядків, мільйони й
мільярди без зміни типу. GUID удвічі ширший (16 байт проти 8), кожен
некластерний індекс несе в собі первинний ключ, а випадкові значення
розкидають вставки по індексу. GUID закладений лише там, де він природний:
`outbox.Messages.MessageId` (ідемпотентність між системами) і
`auth.Admins.EntraObjectId` (id з Entra). Для глядача замовлення й квиток
позначені `OrderNumber` і `Code`, а не `Id`. Якщо знадобиться непередбачуваний
публічний id — окрема колонка `PublicId UNIQUEIDENTIFIER`, без заміни
первинного ключа.

Soft delete — не спільний стовпець `IsDeleted`, а правило «рядок не зникає,
якщо на нього хтось посилається»: довідники вимикають (`IsActive`), фільм
іде в `Archived`, фінансові записи й аудит не видаляє ніхто (прав DELETE
немає). Вимкнений рядок тримає свій `Slug`, `Code` і email — його вмикають
знову, а не створюють дублікат. Видалення акаунта — §11.

### auth

| Таблиця | Колонки | Обмеження, індекси |
|---|---|---|
| ① `Users` — таблиця ASP.NET Core Identity (`IdentityUser<long>`) | `Id BIGINT`; `UserName`, `NormalizedUserName`, `Email`, `NormalizedEmail NVARCHAR(256)`; `EmailConfirmed BIT`; `PasswordHash NVARCHAR(MAX) NULL` (лише Google — NULL); `SecurityStamp`, `ConcurrencyStamp`; `PhoneNumber NVARCHAR(50) NULL`, `PhoneNumberConfirmed`; `TwoFactorEnabled`, `LockoutEnd`, `LockoutEnabled`, `AccessFailedCount`; `FullName NVARCHAR(150) NULL`; `PreferredLang NCHAR(2)`; `IsActive BIT`; `CreatedAt`, `UpdatedAt` | UQ `NormalizedUserName`; UQ `NormalizedEmail` (filtered, `RequireUniqueEmail`); UQ `PhoneNumber` (filtered); `PreferredLang` CHECK ('uk','en') |
| ① `UserLogins`, `UserClaims`, `UserTokens` — службові Identity | `UserLogins`: `LoginProvider` ('Google'), `ProviderKey`, `UserId` | PK (`LoginProvider`, `ProviderKey`) — замінює `UserAuthProviders` з чернетки |
| ② `Admins` | `Id INT`; `EntraObjectId UNIQUEIDENTIFIER`; `Email NVARCHAR(256)`; `FullName NVARCHAR(150)`; `Role NVARCHAR(30)`; `IsActive`; `CreatedAt`, `UpdatedAt` | UQ `EntraObjectId`, UQ `Email`; `Role` CHECK ('SuperAdmin','ContentManager','SupportAgent','Cashier') |

Проти чернетки: `PublicId` прибрано (id користувача бачить лише він сам);
`Provider` 'Apple' немає — вхід прибрано (spec P-SCR-12), SMS — прапорцем.

### catalog

| Таблиця | Колонки | Обмеження, індекси |
|---|---|---|
| ① `ImportJobs` | `Id BIGINT`; `TmdbId INT`; `Kind NVARCHAR(10)`; `Status NVARCHAR(20)`; `Attempts INT`; `ErrorMessage NVARCHAR(1000) NULL`; `DiagnosticId NVARCHAR(100) NULL`; `RequestedBy NVARCHAR(100) NULL`; `CreatedAt`, `UpdatedAt`, `StartedAt`, `FinishedAt` | `Status` CHECK ('Queued','Processing','Ready','Failed'); IX (`TmdbId`, `CreatedAt`) |
| ① `Films` | `Id INT`; `TmdbId INT NULL`; `Slug NVARCHAR(150)`; `TitleUk`, `TitleEn NVARCHAR(200)`; `DescriptionUk`, `DescriptionEn NVARCHAR(MAX) NULL`; `PosterUk`, `PosterEn NVARCHAR(100) NULL` — імена файлів; `Backdrop NVARCHAR(100) NULL`; `DirectorUk`/`DirectorEn`, `CastListUk`/`CastListEn`; `Status NVARCHAR(20)`; `DurationMinutes SMALLINT NULL`; `AgeRating NVARCHAR(10) NULL`; `ReleaseDate DATE NULL`; `TrailerKey NVARCHAR(50) NULL`; `IsFeaturedSlider BIT`; `SliderOrder INT`; `AverageRating DECIMAL(4,2)`; `RatingCount INT`; `TmdbSyncedAt NULL`; `CreatedAt`, `UpdatedAt` | UQ `Slug`; UQ `TmdbId` (filtered); `Status` CHECK ('ComingSoon','NowShowing','Archived'); `AgeRating` CHECK ('0+','12+','16+','18+') або NULL; `AverageRating` CHECK (0–10); IX (`Status`, `ReleaseDate`) |
| ① `Tags` | `Id INT`; `Slug NVARCHAR(80)`; `Category NVARCHAR(30)`; `TmdbId INT NULL`; `NameUk`, `NameEn NVARCHAR(100)`; `IsActive`; `CreatedAt`, `UpdatedAt` | UQ `Slug`; `Category` CHECK ('Genre','Format','Mood'); UQ `TmdbId` (filtered) |
| ① `FilmTags` | `FilmId INT`, `TagId INT` | складений PK; IX (`TagId`) |
| ② `FilmWishlist` | `UserId BIGINT` → `auth.Users`; `FilmId INT` → `catalog.Films`; `CreatedAt` | складений PK; IX (`FilmId`) |
| ④ `FilmReviews` | `Id BIGINT`; `FilmId INT`; `UserId BIGINT`; `Rating TINYINT`; `Comment NVARCHAR(2000) NULL`; `IsApproved BIT`; `CreatedAt` | UQ (`FilmId`, `UserId`); `Rating` CHECK (1–10) |

Чому `ImportJobs` окремо: адмін додає фільм лише за TMDB ID, а рядок `Films`
не можна створити без назв і постера. Завдання фіксує стан і помилку, фільм
з'являється лише з готовими даними. `DurationMinutes` і `AgeRating` NULL-и:
у фільмів «скоро в прокаті» TMDB їх часто не має; сеанс без них не створюють.

### cinema

| Таблиця | Колонки | Обмеження, індекси |
|---|---|---|
| ① `Cinemas` | `Id INT`; `Code NVARCHAR(30)`; `CityUk`/`CityEn`, `NameUk`/`NameEn NVARCHAR(150)`; `AddressUk`/`AddressEn NVARCHAR(300)`; `Phone NVARCHAR(20) NULL`; `Latitude DECIMAL(8,6)`; `Longitude DECIMAL(9,6)`; `IsActive`; `CreatedAt`, `UpdatedAt` | UQ `Code`; координати NOT NULL (карта Leaflet) |
| ① `Halls` | `Id INT`; `CinemaId INT` → `Cinemas`; `NameUk`, `NameEn NVARCHAR(100)`; `IsActive`; `CreatedAt`, `UpdatedAt` | IX (`CinemaId`). Проти чернетки: без `Format`, `RowsCount`, `SeatsPerRow` — формат належить сеансу, розміри — таблиці `Seats` |
| ① `SeatTypes` | `Id INT`; `Code NVARCHAR(30)`; `NameUk`, `NameEn NVARCHAR(80)`; `PriceMultiplier DECIMAL(5,2)` | UQ `Code`; множник CHECK (> 0) |
| ① `Seats` | `Id INT`; `HallId INT` → `Halls`; `SeatTypeId INT` → `SeatTypes`; `RowNumber`, `SeatNumber`, `GridX`, `GridY SMALLINT`; `IsActive` | UQ (`HallId`, `RowNumber`, `SeatNumber`); UQ (`HallId`, `GridX`, `GridY`); IX (`HallId`) |
| ① `Screenings` | `Id BIGINT`; `FilmId INT` → `Films`; `HallId INT` → `Halls`; `StartsAt`, `EndsAt`; `AudioLanguage NCHAR(2)`; `SubtitleLanguage NCHAR(2) NULL`; `Format NVARCHAR(30)`; `BasePrice DECIMAL(10,2)`; `Status NVARCHAR(20)`; `CreatedAt`, `UpdatedAt` | мови CHECK ('uk','en'); `Format` CHECK ('2D','3D','IMAX'); `BasePrice` CHECK (>= 0); `Status` CHECK ('Scheduled','Cancelled','Finished'); IX (`HallId`, `StartsAt`), (`FilmId`, `StartsAt`) |

### orders

| Таблиця | Колонки | Обмеження, індекси |
|---|---|---|
| ① `Orders` | `Id BIGINT`; `OrderNumber NVARCHAR(32)`; `UserId BIGINT NULL` → `auth.Users`; `Status NVARCHAR(20)`; ③ `PaymentMethod NVARCHAR(20)` ('Online','OnSite'); `SubtotalAmount`, `DiscountAmount`, `TotalAmount DECIMAL(10,2)`; `Locale NCHAR(2)`; ④ `PromotionId INT NULL` → `loyalty.Promotions`, `UserSubscriptionId BIGINT NULL` → `loyalty.UserSubscriptions`; `RecipientFullName NVARCHAR(150)`; `RecipientPhone NVARCHAR(20) NULL`; `RecipientEmail NVARCHAR(256)`; `ExpiresAt`; `ConfirmedAt`, `PaidAt`, `CancelledAt NULL`; ② `ReminderSentAt NULL`; `CreatedAt`, `UpdatedAt`; `RowVersion ROWVERSION` | UQ `OrderNumber`; `Status` CHECK ('Pending','Confirmed','Paid','Cancelled','Expired'); IX (`UserId`, `CreatedAt`); IX (`ExpiresAt`) WHERE `Status` = 'Pending' |
| ① `OrderItems` — спільна частина позиції (гроші) | `Id BIGINT`; `OrderId BIGINT` → `Orders`; `Type NVARCHAR(10)`; `Quantity INT`; `UnitPrice`, `DiscountAmount`, `FinalPrice DECIMAL(10,2)`; `CreatedAt`, `UpdatedAt` | `Type` CHECK ('Ticket','Bar'); `Quantity` CHECK (> 0). Стану тут немає: життєві цикли квитка й бару різні, і кожен зберігається раз — у своїй таблиці нижче; це ж робить охоронний індекс місця звичайним відфільтрованим індексом однієї таблиці |
| ① `Tickets` — позиція-квиток (1:1) | `Id BIGINT` = `OrderItems.Id`; `ScreeningId BIGINT` → `Screenings`; `SeatId INT` → `Seats`; `Status NVARCHAR(20)`; `Code NVARCHAR(20)`; `HolderName NVARCHAR(150) NULL`; `ScannedAt NULL`; `ScannedByAdminId INT NULL` → `auth.Admins` | `Status` CHECK ('Reserved','Issued','Used','Refunded','Expired','Cancelled'); UQ `Code` — один код для QR і ручного вводу (ADR-0006); **UQ (`ScreeningId`, `SeatId`) WHERE `Status` IN ('Reserved','Issued','Used')** — охоронний індекс: місце зайняте, доки квиток живий, зокрема пробитий (`Used`) |
| ③ `BarItems` — позиція бару (1:1) | `Id BIGINT` = `OrderItems.Id`; `CinemaId INT` → `Cinemas`; `ProductId INT` → `bar.Products`; `Status NVARCHAR(20)`; `PickupCode NVARCHAR(20)`; `IssuedAt NULL` | `Status` CHECK ('Reserved','Preparing','Ready','Handed','Refunded','Cancelled'); UQ `PickupCode` |
| ③ `Payments` | `Id BIGINT`; `OrderId BIGINT`; `Provider NVARCHAR(20)`; `PaymentMethod NVARCHAR(30) NULL` ('Card','ApplePay','GooglePay','Cash'); `Amount DECIMAL(10,2)`; `Currency NCHAR(3)`; `Status NVARCHAR(20)`; `ExternalTransactionId NVARCHAR(128) NULL`; `PaidAt NULL`; `CreatedAt`; `RowVersion` | `Provider` CHECK ('LiqPay','OnSite'); `Status` CHECK ('Initiated','Succeeded','Failed'); UQ `ExternalTransactionId` (filtered) — повторний вебхук не зараховується двічі |
| ③ `Refunds` | `Id BIGINT`; `OrderId BIGINT`; `PaymentId BIGINT NULL` → `Payments`; `Status NVARCHAR(20)`; `Reason NVARCHAR(500) NULL`; `Amount DECIMAL(10,2)`; `RequestedAt`, `DecidedAt`, `CompletedAt`; `DecidedByAdminId INT NULL` → `auth.Admins`; `ExternalRefundId NVARCHAR(128) NULL`; `RowVersion` | `Status` CHECK ('Requested','Approved','Rejected','Sent','Completed','Failed') |
| ③ `RefundLines` | `Id BIGINT`; `RefundId BIGINT`; `OrderItemId BIGINT` → `OrderItems`; `Amount DECIMAL(10,2)` | UQ (`RefundId`, `OrderItemId`); `Amount` CHECK (> 0) |

Замовлення → позиції → квиток на місце, повернення по позиціях — ADR-0019.
Гроші — у `OrderItems`; стан — у своїй таблиці (`Tickets` / `BarItems`) і
лише один раз: життєві цикли квитка й бару різні. `Confirmed` — замовлення
підтверджене OTP і чекає оплати в касі: платежів немає до S15, а бронювання
має працювати на КТ2.

### bar (③) — `ProductCategories`, `Products`, `ComboItems`, `CinemaProducts`

Як у чернетці. Зміни: `Products.ImageUrl` → `ImageFileName NVARCHAR(100)`
(файл в акаунті медіа); додано `ComboItems` (`ComboProductId`, `ProductId`,
`Quantity`) — без складу комбо неможливо приготувати замовлення.

### loyalty (④) — `SubscriptionPlans`, `UserSubscriptions`, `Promotions`, `StudentDomains`, `StudentVerifications`

Як у чернетці. Зміни: `Promotions.RequiresSheerId` → `RequiresStudentVerification`
(ADR-0015); додано `StudentDomains` (`Domain NVARCHAR(100)` UQ, назва
закладу uk/en, `IsActive`) — довідник доменів закладів; додано
`StudentVerifications`: `UserId`, `Method` ('EmailDomain','Document'), `Status`
('Pending','Approved','Rejected','Expired'), `Email NULL`, `DocumentFileName NVARCHAR(200) NULL`
(файл у приватному контейнері `documents`), `VerifiedAt`, `ExpiresAt`,
`DecidedByAdminId`, `DecidedAt`.

### support (④) — `FaqItems`, `StaticPages`, `Chats`, `ChatMessages`

Як у чернетці. Зміни: `Chats` — додано `GuestEmail NVARCHAR(256) NULL`,
`UserLastReadAt`, `AdminLastReadAt`; у `ChatMessages` замість поліморфного
`SenderId` — `UserSenderId BIGINT NULL` і `AdminSenderId INT NULL` з CHECK за
`SenderType`; без `IsRead`.

### audit (②) — `AdminActions`

`Id BIGINT`; `AdminId INT NULL` → `auth.Admins`; `Action NVARCHAR(100)`;
`EntityType`, `EntityId NVARCHAR(50) NULL`; `Reason NVARCHAR(500) NULL`;
`IpAddress NVARCHAR(45) NULL`; `RequestId NVARCHAR(64) NULL`; `CreatedAt`.
Тільки додавання: прав UPDATE і DELETE не має ніхто, крім адміна сервера.
Без персональних даних і кодів квитків — посилаємося на id запису.

### outbox (③) — `Messages`

`Id BIGINT`; `MessageId UNIQUEIDENTIFIER` UQ; `Type NVARCHAR(100)` (ключ
маршрутизації, `booking.paid`); `Payload NVARCHAR(MAX)` — JSON лише з id;
`TraceParent NVARCHAR(100) NULL`; `OccurredAt`; `PublishedAt NULL`;
`Attempts INT`. IX (`PublishedAt`) WHERE `PublishedAt` IS NULL —
[messaging.md](messaging.md).

## 6. Стани

| Об'єкт | Переходи |
|---|---|
| Замовлення | `Pending` (холд, 15 хв) → `Confirmed` (OTP пройдено) → `Paid`; `Pending` → `Expired`; `Pending`/`Confirmed` → `Cancelled`. «Повернуто» — не статус: рахується з `RefundLines` |
| Позиція-квиток | `Reserved` → `Issued` → `Used`; `Reserved` → `Cancelled` \| `Expired`; `Issued` → `Refunded` \| `Expired` |
| Позиція бару | `Reserved` → `Preparing` → `Ready` → `Handed`; `Reserved` → `Cancelled` \| `Refunded`; після `Preparing` повернення — лише через адміна |
| Повернення | `Requested` → `Approved` → `Sent` → `Completed` \| `Failed`; `Requested` → `Rejected` |
| Завдання імпорту | `Queued` → `Processing` → `Ready` \| `Failed`; помилка → знову `Queued`, після 5 спроб — `Failed` |
| Фільм | `ComingSoon` → `NowShowing` → `Archived` |
| Сеанс | `Scheduled` → `Cancelled` \| `Finished` |

## 7. Хвилі міграцій

| Хвиля | Коли | Що створюємо |
|---|---|---|
| ① | до КТ1 | `catalog.ImportJobs`, `Films`, `Tags`, `FilmTags`; уся `cinema`; `orders.Orders`, `OrderItems`, `Tickets`; таблиці Identity (`Orders.UserId` посилається на `Users`) |
| ② | до КТ2 | `auth.Admins`, `audit.AdminActions`, `catalog.FilmWishlist` |
| ③ | після S14 | `Payments`, `BarItems`, `Refunds`, `RefundLines`, уся `bar`, `outbox.Messages` |
| ④ | demo day | `catalog.FilmReviews`, уся `loyalty`, уся `support` |

Нові схеми створює EF (`EnsureSchema`); таблиці приходять лише разом зі story.

## 8. Доступи й безпека

Коротко; повне рішення й наслідки — [ADR-0021](../adr/0021-database-access.md).

| Схема | `app_api` (Api) | `app_worker` (Worker) | `app_readonly` |
|---|---|---|---|
| `auth` | SELECT, INSERT, UPDATE | SELECT лише колонок `Users`: `Id`, `Email`, `FullName`, `PreferredLang`, `IsActive`, `CreatedAt` | SELECT; `PasswordHash`, `SecurityStamp` — DENY |
| `catalog` | SELECT, INSERT, UPDATE; DELETE на `FilmTags`, `FilmWishlist`, `Tags` | SELECT; UPDATE `ImportJobs`, `Films`, `Tags`; INSERT `ImportJobs`, `Films`, `Tags`, `FilmTags`; DELETE `FilmTags` | SELECT |
| `cinema`, `bar`, `loyalty` | SELECT, INSERT, UPDATE | SELECT | SELECT; `StudentVerifications.DocumentFileName` — DENY |
| `orders` | SELECT, INSERT, UPDATE | SELECT; UPDATE по колонках: `Orders` (`Status`, `ExpiresAt`, `ReminderSentAt`, `UpdatedAt`), `Tickets` (`Status`), `BarItems` (`Status`, `IssuedAt`), `Refunds` (`Status`, `ExternalRefundId`) | SELECT; `Tickets.Code` — DENY |
| `support` | SELECT, INSERT, UPDATE | — | SELECT |
| `audit` | SELECT, INSERT | INSERT | SELECT |
| `outbox` | INSERT | SELECT, UPDATE | SELECT |

- Без `db_datareader`, `db_datawriter` і `db_owner` для застосунку. Схему
  змінює лише ідентичність агента (Entra-адмін сервера), як у Movies.
- DELETE немає ні в кого на фінансових таблицях і аудиті.
- Динамічне маскування на персональних даних; `UNMASK` мають лише ролі
  застосунку. Маска — захист від випкового перегляду, не шифрування.

Персональні дані (мітки конфіденційності для аудиту й масок):

| Колонки | Мітка |
|---|---|
| `auth.Users.PasswordHash`, `orders.Tickets.Code`, `loyalty.StudentVerifications.DocumentFileName` | високо конфіденційно |
| `auth.Users.Email`, `PhoneNumber`, `FullName`; `auth.Admins.Email`, `FullName`; `orders.Orders.RecipientEmail`, `RecipientPhone`, `RecipientFullName`; `orders.Tickets.HolderName`; `support.ChatMessages.MessageText`; `catalog.FilmReviews.Comment`; `audit.AdminActions.IpAddress` | конфіденційно |

Правила доступу до даних у коді:

1. Застосунок ходить у базу під своїм користувачем; інтеграційні тести — теж
   під ним, а не під `sa` чи `dbo`.
2. Усі зовнішні значення — параметри: EF — LINQ, Dapper — параметри об'єктом,
   `FromSqlInterpolated`. Рядок запиту ніколи не збирається конкатенацією чи
   форматуванням із вводу.
3. У логах — `BookingId` / `TmdbId`, не код квитка й не email
   ([logging.md](logging.md) §5).
4. З'єднання: `Encrypt=true`, у хмарі `TrustServerCertificate=false`;
   довіряти самопідписаний сертифікат можна лише локальному контейнеру.

## 9. EF Core

- Один DbContext; кожна ентітя — `ToTable("Films", "catalog")`.
- Стан — enum із `HasConversion<string>()` плюс `HasCheckConstraint`.
- `RowVersion` — `IsRowVersion()`; час — `HasColumnType("datetimeoffset(0)")`;
- Унікальні з фільтром — `HasIndex(...).IsUnique().HasFilter("[TmdbId] IS NOT NULL")`.
- `OrderItems` / `Tickets` / `BarItems` — наслідування table-per-type
  (`UseTptMappingStrategy()`): позиція — база, деталі — похідні; стан — у
  похідних класах, у базового його немає.
- Identity: `IdentityUser<long>`, таблиці перенесені в схему `auth`,
  `RequireUniqueEmail = true`.
- Довідники (`SeatTypes`: Standard, VIP, Couple) — `HasData`; кінотеатри,
  зали, сеанси — окремий seed ⬜.
- Модель без міграції = red у CI (`HasPendingModelChanges`, US-06).
- InMemory-провайдер не знає ані CHECK, ані унікальних індексів — перевірку
  «двоє одночасно» (US-20) робити на SQL-контейнері.

## 10. Хто що робить

| Хто | Що |
|---|---|
| Андрій | ентіті й міграції хвилі ①, `scripts/sql/roles.sql` (ролі й права — тим самим PR, що й міграція), тести під ролями застосунку |
| Олександр | рев'ю схеми, seed-дані кінотеатрів, залів і сеансів |
| Павло | Terraform: сервер Entra-only, TLS 1.2, колація бази, дві ідентичності (Api, Worker), аудит SQL; користувачі бази з SID — як `sql_user` у Movies; змінні середовища |

## 11. Ще відкрито

- Строки зберігання персональних даних: ім'я держателя квитка, контакти
  гостьових замовлень — узгодити з Політикою (`support.StaticPages`). Документи
  студентів видаляються після завершення строку (ADR-0015); врахувати, що
  soft delete у Blob тримає їх ще N днів.
- Видалення акаунта на запит користувача: `IsActive = false` і анонімізація
  персональних даних (`Email`, `PhoneNumber`, `FullName`); рядок лишається,
  бо на нього посилаються замовлення, квитки й відгуки. Узгодити разом зі
  строками зберігання.
- Хто адмін: таблиця `auth.Admins` чи `ENTRA_ADMIN_OBJECT_IDS` — разом з
  ADR-0014 (S7–S8).
- Хто пише зображення товарів бару в акаунт медіа: ADR-0018 дозволяє запис
  лише Worker-у.
- Купівля підписки через замовлення: позиції для цього нема.
- Тотожність аноніма в чаті підтримки.
- Синхронізовано зі spec (14.12): ролі §1 і P-SCR-12 без Apple, P-SCR-09 —
  студентська верифікація, P-SCR-11 — Nominatim/OSM. Лишився seed-контент
  (файл seed-контенту дизайн-системи, поза репозиторієм): відгуки за шкалою 1–10,
  повернення за 2 години, холд 15 хв, статуси замовлення.
