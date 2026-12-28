# SplitBill

Навчальний проєкт — спрощена копія Splitwise. Web API на .NET 9 + Entity Framework Core (PostgreSQL).
Можна створити групу, додавати спільні витрати і дивитись, хто кому скільки винен.

## Функціонал

- реєстрація і вхід (JWT токен)
- створення групи, додавання учасників по email
- додавання витрат: порівну (Equal) або точними сумами (Exact)
- баланси і список "хто кому скільки має віддати"
- повернення боргу (payment)
- фото чека до витрати (JPEG, PNG, WebP до 5 МБ)

## Архітектура

Проєкт зроблений по трирівневій архітектурі:

- `SplitBill.Data` — рівень доступу до даних: сутності (User, Group, Expense, ...), `AppDbContext`, міграції, робота з файловим сховищем
- `SplitBill.Business` — бізнес-логіка: сервіси, DTO, валідація, підрахунок боргів
- `SplitBill.Api` — рівень представлення: контролери, JWT, обробка помилок
- `SplitBill.Tests` — unit тести (xUnit)

Api -> Business -> Data. Контролери нічого не знають про базу, вони тільки викликають сервіси.

## Запуск

```
dotnet build
dotnet test
dotnet run --project SplitBill.Api
```

Перед першим запуском треба вказати рядок підключення до PostgreSQL (можна взяти в Neon):

```
cd SplitBill.Api
dotnet user-secrets set "ConnectionStrings:Default" "postgresql://..."
```

API запускається на http://localhost:5100, таблиці створюються автоматично через міграції.
Swagger: http://localhost:5100/swagger

Приклади запитів є у файлі `SplitBill.Api/SplitBill.Api.http`.

## Ендпоїнти

| Метод | Шлях | Опис |
|---|---|---|
| POST | /api/auth/register | реєстрація |
| POST | /api/auth/login | вхід, повертає токен |
| POST | /api/groups | створити групу |
| GET | /api/groups | мої групи |
| GET | /api/groups/{id} | інформація про групу |
| POST | /api/groups/{id}/members | додати учасника по email |
| POST | /api/groups/{id}/expenses | додати витрату |
| GET | /api/groups/{id}/expenses | всі витрати групи |
| GET | /api/expenses/{id} | одна витрата |
| PUT | /api/expenses/{id}/receipt | додати або замінити чек |
| GET | /api/expenses/{id}/receipt | тимчасове посилання на чек |
| DELETE | /api/expenses/{id}/receipt | видалити чек |
| GET | /api/groups/{id}/balances | баланси і борги |
| POST | /api/groups/{id}/payments | повернути борг |

Помилки: 400 — неправильні дані, 401 — не авторизований, 403 — немає доступу, 404 — не знайдено, 413 — завеликий запит, 503 — сховище недоступне.

## Чеки

Фото лежать у приватному бакеті Neon Object Storage, у базі тільки ключ файлу, тип і назва.
Посилання на фото діє 15 хвилин. Тип файлу перевіряється за першими байтами, а не за розширенням.

Ключі для локального запуску:

```
cd SplitBill.Api
dotnet user-secrets set "Storage:ServiceUrl" "..."
dotnet user-secrets set "Storage:Region" "..."
dotnet user-secrets set "Storage:BucketName" "..."
dotnet user-secrets set "Storage:AccessKeyId" "..."
dotnet user-secrets set "Storage:SecretAccessKey" "..."
```

Без ключів застосунок працює, але запити до чеків повертають 503.

## Деплой на Render

Web Service з `Dockerfile`, Root Directory — `SplitBill`. Змінні середовища:

- `ConnectionStrings__Default` — рядок підключення до бази
- `Jwt__Key` — свій випадковий ключ, від 32 символів
- `Storage__ServiceUrl`, `Storage__Region`, `Storage__BucketName`, `Storage__AccessKeyId`, `Storage__SecretAccessKey`

## Тести

xUnit + Moq + EF Core InMemory. Перевіряється підрахунок боргів (`DebtCalculator`), сервіс груп, витрати, баланси,
чеки (валідатор, сервіс, робота з S3) і обробка помилок. До справжнього сховища тести не звертаються.

## CI

`.github/workflows/splitbill.yml` (в корені репозиторію) — GitHub Actions: при push в main проєкт збирається і запускаються тести.
