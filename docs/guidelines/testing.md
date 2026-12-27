# Тестування

Рішення: [delivery.md](../delivery.md) §7, [tmdb-import.md](../architecture/tmdb-import.md) §4.

## Загальне

- Кожна фіча й кожне виправлення — з тестами; виправлення бага починається з тесту, що падає й відтворює проблему.
- Arrange–Act–Assert, одна поведінка на тест; ім'я описує поведінку: `SeatMap_returns_free_seat_when_not_sold`, `shows error when request fails`.
- Тести детерміновані й незалежні: без спільного стану, без реальної мережі, без залежності від часу й порядку (`TimeProvider`, фейкові таймери).
- Граничні випадки: порожній/null-ввід, межі, шляхи помилок, відмова в доступі (не-адмін → 403).
- Тест, що падає, не послаблювати й не видаляти заради зеленого — виправляти причину.

## Бекенд (xUnit)

- Юніт-тести `Domain`/`Application` — без живих сервісів; підміняються лише порти: фейки `ITmdbClient`, `IImportQueue`, `IBlobStore`.
- Інтеграційні — `WebApplicationFactory<Program>` (див. `tests/CloudFilms.Api.Tests/CloudFilmsApiFactory.cs`), середовище `Testing`, заглушки обов'язкових змінних; SQL і Azurite — сервісні контейнери у CI, не in-memory EF там, де важлива поведінка.
- Кожен Dapper-запит — під інтеграційним тестом на справжній SQL.
- Тестові проєкти — у `tests/` (`CloudFilms.<Проєкт>.Tests`).

## Фронтенд (Vitest + React Testing Library)

- Тестується те, що користувач бачить і робить (`getByRole`, `userEvent`), а не внутрішній стан і деталі реалізації.
- Файли — `frontend/src/**/*.test.{ts,tsx}`; налаштування — `vite.config.ts`, `src/setupTests.ts`.
