# ADR-0009: Логи — stdout + OpenTelemetry, зберігання в Log Analytics

Status: Accepted (Андрій, 26.12)
Date: 2026-12-06
Deciders: Андрій, Павло

## Context

Чотири процеси (nginx, Api, Worker, Redis) і платформа Azure. Треба вміти
відповісти на питання «чому бронювання №123 не прийшло на пошту» ланцюжком
браузер → nginx → Api → черга → Worker → email. Вимоги плану: S2 — логи в
stdout рядком або JSON; S17 — структуровані логи з trace id і trace context
через чергу; моніторинг з денним лімітом.

## Options

1. **Файли на VM** (лог-файли кожного процесу + ротація). Просто почати;
   але контейнери ефемерні, диск заповнюється, пошук по кількох файлах руками,
   зв'язку запит → черга немає.
2. **Збір файлів агентом** (Vector, Fluent Bit, Azure Monitor Agent) →
   Log Analytics. Гнучко; але ще один сервіс і парсинг текстових логів.
3. **Застосунок сам шле структуровані логи й трейси через OpenTelemetry в
   Application Insights; nginx — у файл на VM, його збирає Azure Monitor Agent
   у ту саму Log Analytics.**

## Decision

Обрано варіант 3. Деталі — `docs/architecture/logging.md`.

- Api і Worker: JSON у stdout + OpenTelemetry (Azure Monitor Distro) →
  Application Insights.
- nginx: access- і error-лог у JSON у файл на VM → Azure Monitor Agent →
  Log Analytics.
- Платформа (SQL, Storage, Key Vault): diagnostic settings → Log Analytics,
  налаштовує Terraform.
- Одне місце зберігання й пошуку — Log Analytics workspace (Application
  Insights workspace-based).
- Рівні: Development — Debug; Production — Information, `Microsoft.*` —
  Warning, SQL-команди EF Core і звернення до health-check — вимкнені.
- Кореляція: `traceparent` + `X-Request-Id`; Worker бере той самий trace id
  із повідомлення черги.
- Не логуємо: паролі, OTP, токени, повні коди квитків, персональні дані.
- Аудит дій адміна — окрема таблиця в SQL (`audit.*`), а не в логах.

## Consequences

\+ один пошук (KQL) по запиту, черзі й Worker-у; Grafana й алерти з того ж джерела;
\+ диск VM не заповнюється, ротація логів не наша турбота;
\+ безкоштовного ліміту вистачає з запасом; денний ліміт — страховка.
− JSON у консолі гірше читається людиною — у Development лишаємо текстовий вивід;
− OpenTelemetry додає трохи CPU, пам'яті й залежностей;
− треба стежити за обсягом: семплінг трейсів за потреби;
− nginx доводиться писати у файл на VM — один виняток із «все в stdout».
