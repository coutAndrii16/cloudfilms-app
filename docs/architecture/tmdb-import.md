# Імпорт медіа з TMDB: черга → Worker → Blob → SQL

Рішення — [ADR-0016](../adr/0016-tmdb-media.md) (що зберігаємо) і
[ADR-0018](../adr/0018-public-media-blob.md) (як віддаємо постери). Тут — як
це працює, як запустити локально і хто що робить.

## 0. Як це було в Movies і що ми повторюємо

Один імпорт у Movies (`src/importer.js`) — три кроки для одного фільму:

| Крок у Movies | Звідки брали | Що опинилося в Blob |
|---|---|---|
| 1. Метадані | TMDB: опис, жанри, тривалість, **ключ трейлера на YouTube** | нічого — усе в SQL (колонка `trailer_key`) |
| 2. Постер і мініатюра | постер JPEG з CDN TMDB; мініатюра WebP 342 px, зроблена Worker-ом (sharp) | `posters/{slug}.jpg`, `thumbnails/{slug}.webp` |
| 3. Відео | **сам файл фільму**: відкритий фільм із ліцензією CC, адмін додавав його за прямим посиланням на archive.org | `videos/{slug}.mp4` |

Трейлер у прикладі теж був лише YouTube-ключем у SQL. Файли MP4 в Blob —
не трейлери, а самі фільми: Movies — онлайн-кінотеатр, і його фільми
легально можна завантажити.

| Movies | CloudFilms |
|---|---|
| крок 1: метадані і `trailer_key` | те саме, плюс назви uk/en |
| крок 2: `posters` і `thumbnails` | те саме |
| крок 3: `videos` | немає: фільми не переглядаються, TMDB файлів відео не має |
| — | `backdrops` (фони для hero-слайдера) — наше, у Movies цього не було |
| віддача через застосунок (`/media/<container>/<name>`) | браузер читає з Blob напряму — акаунт медіа публічний (ADR-0018) |

## 1. Хід імпорту

```mermaid
sequenceDiagram
    autonumber
    participant A as Адмін / планувальник
    participant Api as Api
    participant Q as Queue tmdb-import
    participant W as Worker (TmdbImport)
    participant T as TMDB
    participant B as Blob (акаунт медіа)
    participant S as Azure SQL
    A->>Api: додати фільм (tmdbId)
    Api->>Q: {"tmdbId": 8121, "kind": "movie"}
    W->>Q: отримати повідомлення (visibility 5 хв)
    W->>T: метадані uk-UA + en-US
    T-->>W: JSON (постер, фон, ключ трейлера)
    W->>T: завантажити зображення з CDN
    W->>B: posters/{id}.jpg, thumbnails/{id}.webp, backdrops/{id}.jpg
    W->>S: upsert каталогу (одна транзакція)
    W->>Q: видалити повідомлення
```

| Крок | Що | Деталі |
|---|---|---|
| 1. Тригер | хто кладе повідомлення | (а) адмін в адмінці: «Додати фільм за TMDB ID»; (б) планувальник у Worker-і: щодня ставить у чергу фільми прем'єр, щоб підхопити новий трейлер; (в) разовий імпорт початкового каталогу |
| 2. Повідомлення | JSON, UTF-8 | `{"tmdbId": 8121, "kind": "movie", "requestedBy": "admin"}`; TTL 7 днів; у властивостях — `Diagnostic-Id` (trace context) |
| 3. Отримання | щонайменше один раз (at-least-once) | visibility timeout 5 хв — довше за завантаження; повторна обробка безпечна. У Movies — година, бо фільм важить сотні мегабайтів |
| 4. TMDB | один запит метаданих | `GET /3/movie/{id}?language=uk-UA&append_to_response=translations,videos` (+ en-US); у Movies — той самий запит із `append_to_response=videos`; 429/5xx → ретрай із backoff |
| 5. Зображення | з CDN TMDB у Blob (акаунт медіа) | `posters/{tmdbId}.jpg` — JPEG w780 з CDN, як у Movies; `thumbnails/{tmdbId}.webp` — робить Worker із постера, 342 px (у Movies — sharp, у нас — SkiaSharp); `backdrops/{tmdbId}.jpg` — фон w780. Імена детерміновані, повторний запис перезаписує. При завантаженні ставиться `Cache-Control: public, max-age=604800` (7 днів, як у Movies) |
| 6. Трейлер | не файл | з `videos.results` береться офіційний `Trailer` з `site == "YouTube"` → в SQL `catalog.Films.TrailerKey`; те саме, що колонка `trailer_key` у Movies |
| 7. SQL | upsert за `tmdbId`, одна транзакція | назви uk/en, опис, жанри, тривалість, дата, імена файлів зображень, ключ трейлера, `TmdbSyncedAt`; статус імпорту — у `catalog.ImportJobs`: `Queued → Processing → Ready` або `Failed` із текстом помилки, щоб адмін бачив, що не вийшло |
| 8. Кеш | інвалідація | `HybridCache.RemoveAsync("movie:{tmdbId}")` і ключ стрічки |
| 9. Помилки | ретрай і отруйні повідомлення | помилка → фільм у `queued` із текстом помилки, повідомлення знову видно через 60 с; після 5 спроб — `failed`, повідомлення видаляється (як у Movies). Якщо Worker падав посеред обробки й повідомлення 5 разів залишилося необробленим — Storage Queue сам переносить його в `tmdb-import-poison`; на це — алерта |

Ідемпотентність: той самий `tmdbId` може обробитися двічі. Це безпечно:
зображення перезаписуються, рядок оновлюється тим самим upsert-ом.

## 2. Що де зберігається (виправлена таблиця «Дані»)

**Акаунт сховища (Storage Account)** — ресурс в Azure з власною адресою
`<ім'я>.blob.core.windows.net`: всередині — контейнери (Blob) і черги (Queue).
Це не чиїсь облікові дані, а ресурс команди: його створює DevOps через
Terraform у підписці проєкту, окремо для dev і prod. У нас їх два
([ADR-0018](../adr/0018-public-media-blob.md)):

| Акаунт | Що всередині | Хто має доступ |
|---|---|---|
| Медіа — відкритий з інтернету | `posters`, `thumbnails`, `backdrops` | читає кожен (анонімно, лише зображення); пише лише Worker |
| Дані — лише через private endpoint | черга `tmdb-import`; пізніше `tickets` (PDF) і `documents` | лише наші сервіси через managed identity |

| Технологія | Для чого |
|---|---|
| MSSQL Server 2022 (контейнер) | локальна БД у compose |
| Azure SQL Database | прод-БД; той самий T-SQL (тариф — питання №1) |
| EF Core 10 | основний доступ + міграції |
| Dapper | точково на гарячих читаннях після профілювання — [data-access.md](data-access.md) |
| **Azurite (контейнер)** | локальна емуляція Blob і Queue у compose — замість обох акаунтів Azure на ПК розробника |
| **Azure Blob Storage** | зображення, які обробив Worker: `posters` (JPEG з TMDB), `thumbnails` (WebP, згенеровані), `backdrops` (фони) — в акаунті медіа; пізніше `tickets` (PDF) і `documents` — в акаунті даних |
| **Azure Storage Queue** | черга `tmdb-import` в акаунті даних; отруйні повідомлення — `tmdb-import-poison` |
| Redis | кеш L2 + OTP — [redis.md](redis.md) |
| Трейлер | не файл: YouTube-ключ у SQL, відтворення YouTube-плеєром (так і в Movies) |

Чому трейлер не в Blob: TMDB віддає лише ключ YouTube, а завантажувати
відео з YouTube — порушення його умов ([ADR-0016](../adr/0016-tmdb-media.md)).
Чому два акаунти: доступ з інтернету вмикається на рівні акаунту. Постери
браузер має читати сам, а квитки й документи мають бути закритими — тому
вони в різних акаунтах ([ADR-0018](../adr/0018-public-media-blob.md)).

## 3. Віддача постерів

Браузер читає файл з Blob напряму — акаунт медіа має анонімне читання:

```text
https://<медіа-акаунт>.blob.core.windows.net/posters/8121.jpg
```

- Api картинки не віддає: маршруту `/media/*` немає, у nginx немає кешу
  під них. Застосунок не стоїть у шляху статичних файлів.
- У SQL зберігається лише ім'я файлу (`8121.jpg`). Api додає до нього базову
  адресу зі змінної `MEDIA_PUBLIC_BASE_URL` і віддає фронтові готову адресу
  (`posterUrl`). Зміна акаунту або перехід на CDN — це зміна однієї змінної.
- `Cache-Control: public, max-age=604800` ставить Worker при завантаженні.
- Чим це відрізняється від Movies: там Blob був приватний, і картинки йшли
  через застосунок. Для приватних файлів (квитки, документи) так лишається
  і в нас; публічні постери охороняти нема чого.

## 4. Локально на ПК розробника

Blob емулює Azurite — той самий код, та сама адреса виду
`http://127.0.0.1:10000/devstoreaccount1/posters/8121.jpg`.

1. У compose — сервіс `azurite` (образ `mcr.microsoft.com/azure-storage-azurite`,
   порти 10000 — Blob, 10001 — Queue). Без compose — та сама команда вручну:

   ```bash
   docker run -d --name azurite -p 10000:10000 -p 10001:10001 \
     mcr.microsoft.com/azure-storage-azurite
   ```

2. Рядок підключення — з документації Azurite (тестовий акаунт
   `devstoreaccount1`). Лежить у `.env` або User Secrets, не в репозиторії.
   Перемикач у коді: є `STORAGE_CONNECTION_STRING` → підключення за рядком
   (Azurite локально); інакше — `STORAGE_DATA_BLOB_URL`,
   `STORAGE_MEDIA_BLOB_URL`, `STORAGE_QUEUE_URL` + managed identity (хмара).
3. Ініціалізація: скрипт `scripts/azurite-init.sh` створює контейнери й чергу
   (або застосунок у Development створює їх сам при старті). Контейнери
   зображень — з публічним доступом, як у хмарі:

   ```bash
   az storage container create --name posters     --public-access blob --connection-string "$AZURITE_CS"
   az storage container create --name thumbnails --public-access blob --connection-string "$AZURITE_CS"
   az storage container create --name backdrops  --public-access blob --connection-string "$AZURITE_CS"
   az storage container create --name tickets --connection-string "$AZURITE_CS"
   ```

4. Задати `MEDIA_PUBLIC_BASE_URL=http://127.0.0.1:10000/devstoreaccount1`.
   Адреса — з погляду браузера, а не контейнера: порт опубліковано на хост.
5. Покласти повідомлення: через адмінку («Додати фільм») або Azure Storage
   Explorer (підключення «Local Storage Account — emulator») чи
   `az storage message put`.
6. Поки імпорту ще немає, покласти постер вручну — і перевірити, що він
   читається без ключа:

   ```bash
   az storage blob upload --container-name posters --name 8121.jpg \
     --file poster.jpg --connection-string "$AZURITE_CS"
   ```

   Потім відкрити в браузері `http://127.0.0.1:10000/devstoreaccount1/posters/8121.jpg`.
   Доки в Azurite порожньо, фронт показує заглушки з `frontend/public`.
7. Перевірити: лог Worker-а; у Storage Explorer — файли в `posters` і
   `thumbnails`; в SQL — рядок фільму; на сторінці фільму — постер і трейлер.

Тести: unit-тести не ходять у TMDB — `ITmdbClient` підмінюється фейком
(вимога S4). Інтеграційні тести з Azurite — у CI як service container;
з'являються разом із реальною роботою зі сховищем (S9–S10).

## 5. Хто що робить

| Хто | Локально (кожен ПК) | У Azure |
|---|---|---|
| Андрій (дев) | код Worker-а `TmdbImport`, `ITmdbClient` з ретраями, генерація мініатюр, `Cache-Control` при завантаженні, інтерфейси `IBlobStore` / `IImportQueue`, адмін-мутація, рядок `azurite` у compose, тести | — |
| Павло (DevOps) | рев'ю compose у PR (крос-рев'ю) | Terraform: два акаунти — медіа (`posters`, `thumbnails`, `backdrops`: анонімне читання рівня Blob, shared access key off) і даних (черга, `tickets`, `documents`: public access off, shared access key off, private endpoints Blob і Queue, private DNS); RBAC для managed identity на відповідних акаунтах (`Storage Blob Data Contributor`, `Storage Queue Data Contributor`); diagnostic settings, soft delete; змінні середовища на VM; алерта на `tmdb-import-poison` |

Правило: усе, що потрібно щоб код працював локально, пише дев, і це живе
в репозиторії застосунку; усе, що створює ресурси в Azure, — Terraform у
репозиторії інфраструктури, пише DevOps.
