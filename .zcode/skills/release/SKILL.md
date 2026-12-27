---
name: release
description: Підготувати й перевірити реліз CloudFilms — чекліст готовності PR у develop чи релізу develop → main, release notes з git log, план відкату, smoke після деплою. Використовуй, коли йдеться про реліз, deploy, випуск версії, деплой на dev чи prod, тег vX.Y.Z.
when_to_use: користувач згадує реліз, деплой, release, тег, «пора вливати», «готовий PR».
---

# Реліз

Деплоїть пайплайн Azure DevOps (`pipelines/app.yml`, пише Павло) — агент нічого не деплоїть сам. Джерела: [contract.md](../../../docs/contract.md), [delivery.md](../../../docs/delivery.md).

| Середовище | Коли | Хто |
|---|---|---|
| local | `docker compose up --build` вручну | кожен дев |
| dev | автоматично після злиття в `develop` | пайплайн |
| prod | після апруву PR `develop → main` (ff-only), тег `vX.Y.Z` | Андрій апрувує |

## Процедура

1. Визнач ціль: PR у `develop` чи реліз у `main`. Незрозуміло — запитай.
2. Перевір дерево: `git status --short` чисте, гілка від `develop`. Прогони `dotnet format --verify-no-changes`, `dotnet build CloudFilms.slnx -c Release`, `dotnet test CloudFilms.slnx -c Release`; у `frontend/` — `npm ci && npm run lint && npm test && npm run build`. Зупинись на першій невдачі й доповість.
3. Контракт API: зміна ендпоінта — оновлені `docs/api/schema.graphql`, `schema.admin.graphql`, `openapi.yaml` у тому ж PR; типи фронту згенеровані заново.
4. Міграції: зміна моделі без міграції = red у CI; кожна міграція сумісна з попереднім релізом (expand/contract) — прибрання старого лише наступним релізом.
5. Недописані фічі приховані feature flag (`FEATURES__*`).
6. Release notes з `git log <останній тег>..HEAD` — згрупуй за feat / fix / chore / infra / docs.
7. Покажи чекліст і план відкату: відкат = передеплой попереднього тега `sha-…` (у prod пайплайн робить його сам, якщо `/healthz` не відповів); міграції не відкочуються — тому expand/contract.
8. Злиття, тег і push — лише після явного підтвердження в цій розмові; prod — завжди після апруву.
9. Після деплою — smoke і звіт: `GET /healthz` → `200 {"status":"ok"}`; на VM `/healthz?deep=1` (SQL, Blob, Queue, Redis); `newman run tests/api/cloudfilms.postman_collection.json --folder smoke -e tests/api/environments/<dev|prod>.json`.
