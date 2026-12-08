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
