# ADR-0001: Стек і модель розгортання

Status: Accepted
Date: 2026-12-04
Deciders: Андрій (апрув 04.12), команда CloudFilms

## Context

CloudFilms — вебзастосунок бронювання квитків у кінотеатри (не онлайн-кінотеатр):
глядач обирає фільм/сеанс/місця, адмін керує каталогом. Факти й обмеження:

- **Команда:** 4 особи — Андрій (бекенд/PO), Павло (DevOps/DevSecOps), Олексій
  (фронт/дизайн), Олександр (фронт/БД). Тижневі спринти гуртка: КТ1 22.12
  (працює локально, CI зелений), КТ2 13.04 (HTTPS у Azure), demo day 25.05.
- **Еталон:** демо Movies — та сама цільова архітектура (App VM з контейнерами,
  Azure PaaS через private endpoints, IaC, CI/CD, managed identity, без секретів
  у Git). Застосунок має відтворити ці патерни.
- **Бюджет:** близько $0 — студентський проєкт, платимо тільки за потрібний мінімум.
- **Домен:** uk/en; три рівні доступу (анонім / Google+пароль+OTP / Entra ID);
  зовнішні джерела даних (TMDB, OSM), оплата LiqPay після S14.

## Options

1. **App Service + PaaS** — найменше DevOps-роботи, але не показує мережу, nginx
   і контроль деплою; вартість вище.
2. **Container Apps + PaaS** — серверлесс-контейнери; той самий мінус: занадто
   багато «магії» для навчальних цілей.
3. **App VM (Ubuntu) з nginx + контейнери Api/Worker/Redis + Azure PaaS
   (SQL, Blob, Queue, Key Vault) через private endpoints + окрема build-agent VM** —
   модель Movies.
4. **Мікросервіси (наприклад AKS)** — 4 людини і 6 місяців: надто дорога експлуатація;
   модель моноліту достатня.
5. «Нічого не робити» (без контейнерів/IaC) — не виконує план гуртка (КТ2 вимагає
   HTTPS у хмарі з відтворюваною інфраструктурою).

## Decision

Обрано варіант 3: **ASP.NET Core 10 (LTS) — модульний моноліт: Api + Worker;
React 19 + TypeScript + Vite SPA за nginx на App VM; Azure SQL / Blob / Queue /
Key Vault через private endpoints; Azure DevOps + self-hosted build agent;
Terraform + Ansible + cloud-init**, бо ця модель відтворює архітектуру Movies
(навчальна мета), дає повний контроль над nginx/TLS/кешем при мінімальній вартості,
а модульний моноліт реально супроводжувати команді з 4 людей.

Деталі стеку (апрувнуто 04.12): EF Core 10 + Dapper точково (ADR-0002);
Redis як L2 і OTP (ADR-0003); Storage Queue (ADR-0004); автентифікація —
Identity + Google + Entra ID (ADR-0005); Tailwind + shadcn/ui, TanStack Query +
Redux Toolkit на фронті; Azure Communication Services для email; OpenTelemetry →
Application Insights. Повний список — `docs/Технологічний_стек_2026-12-04.md`.

## Consequences

\+ патерни Movies переносяться майже дослівно: cloud-init, Ansible-ролі
  (nginx, app_service, sql_user, redis), pipelines, деплой-відкат;
\+ повний контроль над nginx: TLS, rate limit, security headers, статика SPA;
\+ один діалект SQL локально (MSSQL-контейнер) і в проді (Azure SQL);
\+ фронтендери працюють за OpenAPI-контрактом незалежно від бекенду.
− патчі ОС і systemd — наша відповідальність, не провайдера;
− одна App VM — SPOF (усвідомлено, через вартість; див. architecture.md);
− конфігурації більше, ніж з App Service: Terraform + Ansible + ролі;
− .NET 10 SDK потрібен на build-агенті і VM; MSSQL-контейнер x64 — на ARM-машини
  перевірити образи.
