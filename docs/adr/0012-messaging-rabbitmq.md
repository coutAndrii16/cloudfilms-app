# ADR-0012: RabbitMQ для доменних подій; Storage Queue лишається

Status: Accepted (свідоме навчальне рішення; входить разом із платежами)
Date: 2026-12-06
Deciders: Андрій (ініціатива), Павло (експлуатація)

## Context

ADR-0004 обрав Azure Storage Queue для `tmdb-import`. З'являється нова
задача: після оплати подія `booking.paid` має кілька незалежних споживачів —
згенерувати PDF квитка, надіслати лист, оновити статистику. Storage Queue —
черга типу «одне повідомлення → один споживач»: щоб роздати подію трьом, Api
мусить написати три повідомлення, і якщо між ними впаде процес — дані
розійдуться. Обсяги малі, тож потреба в брокері слабка; рішення приймається
свідомо — як із Redis (ADR-0003) — щоб команда попрацювала з чергою з
маршрутизацією.

## Options

1. **Лише Storage Queue:** по черзі на кожного споживача + таблиця outbox.
   Працює; але fan-out емулюється кодом, dead-letter — вручну.
2. **Azure Service Bus (топіки).** PaaS-відповідь на fan-out; але платний
   namespace і менше розуміння внутрішнього устрою брокера.
3. **RabbitMQ у контейнері на App VM.** Topic exchange, ack, dead-letter
   exchange — $0, та сама модель деплою, що й Redis.
4. **Kafka.** Відхилена раніше (ADR-0004): обсяги не ті.

## Decision

Обрано варіант 3 для доменних подій; Storage Queue лишається за `tmdb-import`
(пайплайн імпорту з Movies — ADR-0016).

- Exchange `cloudfilms.events` (topic), routing key = ім'я події
  (`booking.paid`, `booking.cancelled`);
- черги за споживачем: `tickets.documents`, `notifications.email`,
  `stats.update`; dead-letter exchange `cloudfilms.dlx`;
- видавець в Api через **Transactional Outbox** — рядок події пишеться в тій
  самій транзакції SQL, розсилає Worker;
- споживачі — BackgroundService в Worker-і; кожен ідемпотентний (at-least-once);
- деплой: контейнер у compose; на VM — роль Ansible; без публічного доступу;
  пароль — із Key Vault; черги durable, повідомлення persistent.

Коли входить: разом із платежами й сповіщеннями (після S14), не в КТ1.

## Consequences

\+ один платіжний вебхук → кілька незалежних споживачів, кожен зі своїм
  ретраєм і dead-letter чергою;
\+ практика: exchanges, routing keys, ack/nack, DLX, outbox — переносне знання
  (AMQP — той самий, що й у хмарі);
\+ $0 і повний контроль.
− два брокери в експлуатації (Storage Queue + RabbitMQ): ще один stateful-сервіс —
  моніторинг глибини черг і пам'яті, алерти;
− outbox додає таблицю і затримку в секунди;
− на кожного споживача — дисципліна ідемпотентності.
