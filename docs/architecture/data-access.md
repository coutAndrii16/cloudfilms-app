# EF Core і Dapper: хто за що відповідає

Рішення — [ADR-0002](../adr/0002-data-access.md). Тут — як вони ділять роботу
і правила, яких тримаємося в коді.

## 1. Коротка відповідь

Схему знає лише EF Core: усі таблиці — це класи-сутності, будь-яка зміна
схеми — міграція EF. Dapper схеми не знає і нічого не створює: це інструмент,
який виконує написаний руками SQL і мапить результат у DTO.

Питання «якщо є ентітя, навіщо Dapper» має просту відповідь: **ентітя описує
дані, а не спосіб їх читати.** Для більшості запитів вистачає EF. Для
двох-трьох гарячих читань (наприклад, схема залу на сеанс: місце, стан, ціна
і тип за один запит) написаний руками SQL читається з однією передачею в базу
замість кількох. «Гарячі» — не вгадані, а знайдені профілюванням.

## 2. Хто що робить

| | EF Core | Dapper |
|---|---|---|
| Знає схему | так — класи й міграції | ні — лише текст SQL |
| Пише дані | так, увесь запис | ні |
| Міграції | так | — |
| Читання | більшість | 2–3 гарячих читання після профілювання |
| Результат | entity або DTO через проекцію `Select` | DTO |
| Перейменування колонки | ламає компіляцію — видно одразу | не помітно: SQL рядком, помилка лише в рантаймі |

## 3. Правила

1. Схема — лише через міграції EF. Dapper не виконує `CREATE` / `ALTER`.
2. Запис — лише EF: транзакції, change tracking, збереження зв'язків.
3. Dapper — лише читання, лише в класах `*Queries` (наприклад, `SeatMapQueries`).
4. Спершу профілювання (лог повільних запитів), потім Dapper. Не навпаки.
5. Усі значення в SQL — параметри. Рядок запиту не збирається конкатенацією
   з вхідних даних.
6. Кожен Dapper-запит покрито інтеграційним тестом на справжній SQL
   (у CI — контейнер): помилку в рядку компілятор не покаже.
7. Той самий рядок підключення і той самий connection, що в DbContext:
   `db.Database.GetDbConnection()` — без другого пула, у тій самій транзакції.

## 4. Приклад

Імена таблиць і колонок — за схемою в [database.md](database.md) (ADR-0020, Proposed).

```csharp
public sealed class SeatMapQueries(DbContext db)
{
    public async Task<List<SeatRow>> GetSeatMapAsync(int sessionId, int hallId, CancellationToken ct)
    {
        var connection = db.Database.GetDbConnection();
        // Значення — лише параметри (@sessionId, @hallId); текст запиту сталий.
        const string sql = """
            SELECT s.Id, s.RowNumber, s.SeatNumber, s.GridX, s.GridY,
                   st.Code AS SeatType,
                   CASE WHEN t.Id IS NULL THEN 'free' ELSE 'taken' END AS State
            FROM cinema.Seats AS s
            JOIN cinema.SeatTypes AS st ON st.Id = s.SeatTypeId
            LEFT JOIN orders.Tickets AS t
                   ON t.SeatId = s.Id AND t.ScreeningId = @sessionId
                  AND t.Status IN ('Reserved', 'Issued', 'Used')
            WHERE s.HallId = @hallId
            ORDER BY s.RowNumber, s.SeatNumber
            """;

        var command = new CommandDefinition(sql, new { sessionId, hallId }, cancellationToken: ct);
        var rows = await connection.QueryAsync<SeatRow>(command);
        return rows.AsList();
    }
}
```

Той самий запит через EF (`Include` + проекція) був би кількома звертаннями
або важкою проекцією; тут — одне звернення й DTO без вкладеностей для схеми залу.
Поки профілювання не покаже, що EF-варіант повільний, цей клас не пишемо.

## 5. Хто що робить

Це внутрішня справа бекенда: рішення «цей запит іде через Dapper» приймає
Андрій, і в PR мають бути числа профілювання.
