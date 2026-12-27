# Логи: хто пише, куди потрапляють, де зберігаються

Рішення — [ADR-0009](../adr/0009-logging.md). Тут — конкретика для дева і DevOps.

## 1. Джерела (не лише App)

| Джерело | Що пише | Куди | Хто налаштовує |
|---|---|---|---|
| Api | запити, бізнес-події (бронювання створено, сплачено), помилки, звернення до SQL / Blob / TMDB / email | stdout (JSON) → Application Insights | дев |
| Worker | кожне повідомлення черги: отримано / оброблено / помилка; стан таймер-сервісів | stdout (JSON) → Application Insights | дев |
| nginx | access-лог (запит, статус, час, `request_id`), error-лог | файл на VM (JSON) → Azure Monitor Agent → Log Analytics | DevOps |
| Платформа Azure | SQL (аудит, дедлоки), Storage (запити до Blob і Queue), Key Vault (доступ до секретів) | diagnostic settings → Log Analytics | DevOps (Terraform) |
| ОС VM | syslog: sshd, systemd, docker | Azure Monitor Agent → Log Analytics | DevOps |
| Azure Pipelines | вивід кроків CI/CD | зберігає сам Azure DevOps | — |

## 2. Формат і рівні

- Застосунок: `ILogger<T>` + JSON Console (`builder.Logging.AddJsonConsole()`),
  телеметрія — Azure Monitor Distro (`AddOpenTelemetry().UseAzureMonitor()`).
- Кожен запис: час, рівень, категорія, повідомлення, `TraceId`, `RequestId`
  (`X-Request-Id` від nginx), ім'я сервісу (`cloudfilms-api` / `cloudfilms-worker`), середовище.
- Рівні задаються змінними середовища:

```text
Logging__LogLevel__Default=Information                                    # Production; Development — Debug
Logging__LogLevel__Microsoft=Warning
Logging__LogLevel__Microsoft.EntityFrameworkCore=Warning                # SQL-команди у проді не пишемо
Logging__LogLevel__Microsoft.AspNetCore.Diagnostics.HealthChecks=Error   # інакше /healthz пише рядок кожні 10 с
```

- nginx: власний `log_format` у JSON із `$request_id`, `$upstream_status`,
  `$request_time`; той самий id іде в Api заголовком `X-Request-Id`.
- Локальний буфер на VM — не сховище: ротація docker-логів (`max-size=10m`, `max-file=3`).

## 3. Де зберігаються результати

| Що | Де | Термін |
|---|---|---|
| Запити, трейси, винятки, логи Api і Worker | Application Insights (workspace-based): `AppRequests`, `AppTraces`, `AppDependencies`, `AppExceptions` | 30 днів |
| nginx, syslog, платформа | та сама Log Analytics workspace: `NginxAccess_CL`, `Syslog`, `AzureDiagnostics` | 30 днів |
| Аудит дій адміна (хто схвалив знижку, пробив квиток) | SQL, таблиця `audit.AdminActions` | увесь строк проєкту |
| Вивід pipeline | Azure DevOps | за політикою організації |

Одне сховище — Log Analytics workspace; Grafana й алерти читають із нього.
Денний ліміт — страховка від рахунку.

## 4. Кореляція: один запит крізь чергу

```text
браузер → nginx (X-Request-Id) → Api (TraceId)
        → повідомлення черги (властивість Diagnostic-Id = traceparent)
        → Worker (новий trace із батьківським; у логах BookingId / TmdbId)
```

- Api кладе в повідомлення властивість `Diagnostic-Id` (`traceparent`) —
  вимога S17 «trace context через чергу».
- У логах бізнес-операцій — `BookingId` / `TmdbId`, а не код квитка й не повний email.
- Пошук у KQL за `BookingId` чи `OperationId` показує всі ланки.

## 5. Чого в логах немає

Паролі, OTP, токени, cookie, повні коди квитків, повні email (маскуємо:
`a***@domain.ua`). Номерів карт у нас і немає — оплата йде на стороні LiqPay.

## 6. Швидкі запити (KQL)

```kusto
// Помилки за годину за сервісом
AppTraces
| where Timestamp > ago(1h) and SeverityLevel >= 3
| summarize count() by AppRoleName, Message

// Повільні залежності за добу
AppDependencies
| where Timestamp > ago(24h)
| summarize p95 = percentile(DurationMs, 95), n = count() by Name, Target
| top 20 by p95 desc

// Усі ланки одного бронювання
union AppTraces, AppRequests, AppDependencies
| where Timestamp > ago(24h) and Properties.bookingId == "B-1024"
| project Timestamp, AppRoleName, Message, Name, OperationId
| order by Timestamp asc
```

## 7. Алерти в Teams (S17)

| Алерта | Умова |
|---|---|
| Застосунок недоступний | `/healthz` не дає 200 дві перевірки поспіль |
| Зростання помилок | понад 20 Error за 5 хв |
| Отруйні повідомлення | довжина `tmdb-import-poison` > 0 |
| Черга стоїть | `tmdb-import` не спорожнюється понад 30 хв |
| Диск VM | заповнений на понад 85 % |
| Сертифікат | закінчується менш ніж за 14 днів |

## 8. Хто що робить

| Хто | Що |
|---|---|
| Дев (Андрій) | JSON-логер, категорії й рівні, `BookingId` у логах, `Diagnostic-Id` у повідомленнях черги, маскування персональних даних |
| DevOps (Павло) | підключення Application Insights (змінна `APPLICATIONINSIGHTS_CONNECTION_STRING`), Azure Monitor Agent і правило збору (Terraform), diagnostic settings, Log Analytics з денним лімітом, Grafana, алерти |
