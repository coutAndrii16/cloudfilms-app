## Що змінено

<!-- що і навіщо, 1–5 рядків -->

## Задача

<!-- GitHub: Closes #12 · в Azure Repos: AB#123 -->

## Як перевірено

- [ ] Локально запускається
- [ ] Тести проходять (`dotnet test CloudFilms.slnx`, у `frontend/` — `npm test`)

## Чекліст

- [ ] Жодних секретів у змінах
- [ ] Змінені схеми в `docs/` оновлено
- [ ] `dotnet format --verify-no-changes` і `npm run lint` чисті
- [ ] Новий пакет або версія — окремим PR: lock-файли й `docs/versioning.md` оновлено (ADR-0017)
- [ ] Змінено API — `docs/api/` оновлено в цьому ж PR
- [ ] Змінено модель БД — є міграція, сумісна з попереднім релізом
- [ ] Прийнято нове рішення — записано в `docs/decisions/Уточнення_та_рішення_<дата>.md`

<!--
Хто має схвалити — власники коду в .github/CODEOWNERS:
- src/, tests/ (бекенд) — Андрій
- frontend/ (фронт) — Олексій
- схема БД і міграції — Олександр
- docs/contract.md, pipelines/, scripts/, compose.yaml, .env.example — Павло
- PR у main (реліз) — Андрій
-->
