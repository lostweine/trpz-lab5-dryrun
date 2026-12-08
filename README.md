# TR-43-team-project
StudentTasker
Навчальний проєкт з дисципліни «Технології розробки програмного забезпечення»

Склад команди  
| Лютеревич Дар’я | Team Lead / Координатор репозиторію | [@liuterevychdariatr43](https://github.com/liuterevychdariatr43) |  
| Шум Дмитро | Розробник (Автор змін) | [@lostweine](https://github.com/lostweine) |  
| Лєбідинський Дмитро | Reviewer (Рецензент) | [@lebidinskijdima-tech](https://github.com/lebidinskijdima-tech) |  
| Касян Владислав | QA / CI Engineer | [@Kasian-Vladyslav](https://github.com/Kasian-Vladyslav) |  

Структура проєкту

Проєкт побудований на платформі .NET 8 і містить такі модулі:
* `src/StudentTasker.Api` — REST API сервер.
* `src/StudentTasker.Client` — консольний клієнтський додаток.
* `tests/StudentTasker.Tests` — модуль автоматизованого xUnit-тестування.

## Налаштування та запуск бази даних (SQLite / Sprint 1)

Локальна база даних SQLite зберігається у каталозі `%LocalAppData%\StudentTasker\studenttasker.db` (поза репозиторієм).

1. Застосувати міграції EF Core до локальної бази:
   ```powershell
   dotnet ef database update --project src/StudentTasker.Api