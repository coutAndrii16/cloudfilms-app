---
description: Виправити work item (Azure Boards) від аналізу причини до тестів
argument-hint: <id work item або його текст>
allowed-tools: Read, Grep, Glob
---

Виправ work item: $ARGUMENTS

1. Прочитай задачу. Якщо заданий номер — `az boards work-item show --id <id> --output json` (Azure CLI з розширенням azure-devops). Якщо CLI недоступний — попроси текст задачі.
2. Знайди відповідний код у `src/` і/або `frontend/`; сформулюй причину в 1–2 реченнях.
3. Напиши тест, що падає й відтворює проблему (`docs/guidelines/testing.md`).
4. Зроби мінімальне виправлення за правилами `docs/guidelines/`.
5. Прогони перевірки: для бекенду `dotnet build CloudFilms.slnx && dotnet test CloudFilms.slnx`, для фронту `cd frontend && npm run lint && npm test`. Усе має пройти.
6. Гілка `fix/<id>-<короткий-слаг>` від `develop` і коміт із Conventional Commit, що посилається на задачу (`Fixes AB#<id>`), — тільки після підтвердження користувача.
7. Підсумок: причина, зміни, додані тести. Без push без запиту.
