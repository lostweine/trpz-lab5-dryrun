# Матриця простежуваності вимог (Requirements Traceability Matrix, RTM)

| ID вимоги | Опис вимоги | Use Case | Критерій приймання | Проєктний артефакт (v1.0) |
| :--- | :--- | :--- | :--- | :--- |
| **FR-01** | Керування навчальними предметами | UC-01 «Створити предмет» | AC-01 | Use Case Diagram, Class Diagram (`Subject`), Activity UC-01 |
| **FR-02** | Додавання нового завдання з дедлайном | UC-02 «Додати завдання» | AC-02 | Use Case Diagram, Class Diagram (`Task`), Activity UC-02 |
| **FR-03** | Зміна статусу виконання завдання | UC-03 «Змінити статус завдання» | AC-03 | Use Case Diagram, Class Diagram (`TaskStatus`), Activity UC-03 |
| **FR-04** | Перегляд та сортування списку завдань | UC-04 «Переглянути та відсортувати список завдань» | AC-04 | Use Case Diagram, Class Diagram, Activity UC-04 |
| **FR-05** | Редагування та видалення завдань | UC-05 «Редагувати / видалити завдання» | AC-05 | Use Case Diagram, Class Diagram, Activity UC-05 |
| **NFR-01** | Час відповіді системи ≤ 1 с (до 500 завдань) | UC-04 | Метрика NFR-01 (≤ 1 с) | План перевірки у ЛР №4 (`implementation-plan.md`) |
| **NFR-02** | Збереження даних між сеансами (100%) | UC-01, UC-02, UC-03, UC-05 | Метрика NFR-02 (100% збереження) | Class Diagram, План перевірки у ЛР №4 |
