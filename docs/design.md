# Проєктування версії v1.0

## Діаграма варіантів використання (Use Case Diagram)
Діаграма показує зовнішнього актора (Студента) та його цілі у межах першої версії системи.
![Use Case Diagram](images/use-case.svg)

## Діаграма класів (Class Diagram)
Діаграма відображає предметні сутності, їхні атрибути, методи та зв'язки з кратностями.
![Class Diagram](images/class-diagram.svg)

## Обґрунтування State Machine Diagram
State Machine Diagram для об'єкта Task у версії v1.0 не будувалася, оскільки життєвий цикл завдання в межах системи є лінійним і зводиться лише до трьох базових статусів із переліку `TaskStatus` (`Pending` — активне при створенні у UC-02, `Completed` — позначене виконаним у UC-03, `Overdue` — прострочене при фільтрації та перевірці дедлайнів у UC-04). Переходи між цими станами не містять складних розгалужень, циклів повернення чи специфічних бізнес-правил, залежних від стану, тому опису в Class Diagram та Activity Diagrams достатньо для однозначної реалізації v1.0.

## Модель збережуваних даних (Sprint 1 / EF Core + SQLite)
Для забезпечення постійного збереження (NFR-02) у проєкті впроваджено патерн Repository (`ISubjectRepository`, `ITaskRepository`) та контекст `StudentTaskerDbContext` (SQLite).

```mermaid
classDiagram
    class Subject {
        +int Id
        +string Name
        +string TeacherName
    }
    class TaskItem {
        +int Id
        +int SubjectId
        +string Title
        +string? Description
        +DateTime Deadline
        +TaskStatus Status
    }
    class TaskStatus {
        <<enumeration>>
        Pending
        Completed
        Overdue
    }
    Subject "1" --> "0..*" TaskItem : містить
    TaskItem --> TaskStatus : має статус
```

## Sprint 2: пакетне планування завдань предмета (US-08, US-07)

### Зміни моделі даних
До `TaskItem` додано необов'язкове поле `Description` (`TEXT`, до 1000 символів, `NULL` для раніше створених завдань). Зміну схеми виконує міграція `AddTaskDescription` (`20261210142241`); наявні записи зберігають ідентифікатори й значення, а нове поле для них дорівнює `NULL`.

### Предметне правило `StudyWorkloadRule`
Правило є чистою функцією без доступу до БД і HTTP: поточний час передається параметром. Результат — `WorkloadValidationOutcome` (дозвіл/відмова, код помилки, попередження).

| Умова | Результат | Код |
| --- | --- | --- |
| Порожня назва предмета | Відмова | `empty_subject_name` |
| Порожнє ПІБ викладача | Відмова | `empty_teacher_name` |
| Менше 2 завдань у пакеті | Відмова | `too_few_tasks` |
| Більше 10 завдань у пакеті | Відмова | `too_many_tasks` |
| Порожня назва завдання | Відмова | `empty_task_title` |
| Дедлайн не в майбутньому | Відмова | `invalid_deadline` |
| Період між першим і останнім дедлайном понад 120 днів | Відмова | `span_too_large` |
| Понад 3 дедлайни в межах 7 днів (4 і більше) | Попередження, операція дозволена | — |

Дедлайн без вказаного часового поясу (`DateTimeKind.Unspecified`) трактується як UTC.

### Відповідальності компонентів
Ендпоінт `POST /api/subjects/batch-plan` (`Program.cs`) приймає запит і формує HTTP-відповідь (201, 400, 409, 500); `SubjectBatchPlanService.CreateBatchPlanAsync` координує сценарій, перевіряє дублікат назви предмета без урахування регістру і зберігає предмет та завдання однією транзакцією; `StudyWorkloadRule` перевіряє правила; доступ до даних виконується через `StudentTaskerDbContext` (SQLite). Послідовність викликів показано в [UC-06](UC-06.md).
