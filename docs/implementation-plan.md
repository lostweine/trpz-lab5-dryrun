# Діаграма класів реалізації (Sprint 3, v2.0.0)

## Серверна частина (`StudentTasker.Api`)

```mermaid
classDiagram
    class Program {
        +MapGet("/api/subjects")
        +MapPost("/api/subjects/batch-plan")
        +MapGet("/api/tasks")
        +MapGet("/api/tasks/search")
        +MapGet("/api/tasks/export/ics")
        +MapGet("/api/tasks/upcoming")
        +MapPost("/api/tasks")
        +MapPut("/api/tasks/:id")
        +MapPatch("/api/tasks/:id/status")
        +MapDelete("/api/tasks/:id")
    }
    class TaskManagementService {
        +GetSubjects()
        +GetTasks()
        +CreateTask(request)
        +UpdateTask(id, request)
        +DeleteTask(id)
    }
    class TaskStatusService {
        +ToggleTaskStatus(id)
        +SetTaskStatus(id, status)
    }
    class TaskSearchService {
        +SearchTasks(q, onlyOverdue)
    }
    class SubjectBatchPlanService {
        +CreateBatchPlanAsync(request, ct)
    }
    class UpcomingDeadlinesRule {
        +int MinDays
        +int MaxDays
        +Select(tasks, days, currentTimeUtc) UpcomingDeadlinesOutcome
    }
    class UpcomingDeadlinesOutcome {
        +bool IsAllowed
        +string ErrorCode
        +string ErrorMessage
        +IReadOnlyList~TaskDto~ Items
    }
    class StudyWorkloadRule {
        +Evaluate(tasks, currentTimeUtc)
        +NormalizeToUtc(value) DateTime
    }
    class IcsCalendarFormatter {
        +FormatTasks(tasks, generatedAtUtc) string
    }
    class ISubjectRepository
    class ITaskRepository
    class TaskDto

    Program ..> TaskManagementService
    Program ..> TaskStatusService
    Program ..> TaskSearchService
    Program ..> SubjectBatchPlanService
    Program ..> UpcomingDeadlinesRule
    Program ..> IcsCalendarFormatter
    TaskManagementService --> ISubjectRepository
    TaskManagementService --> ITaskRepository
    TaskStatusService --> ITaskRepository
    TaskSearchService --> ITaskRepository
    SubjectBatchPlanService --> ISubjectRepository
    SubjectBatchPlanService --> ITaskRepository
    SubjectBatchPlanService ..> StudyWorkloadRule
    UpcomingDeadlinesRule ..> UpcomingDeadlinesOutcome : повертає
    UpcomingDeadlinesRule ..> TaskDto : відбирає
    UpcomingDeadlinesRule ..> StudyWorkloadRule : NormalizeToUtc
```

## Клієнтська частина після рефакторингу (`StudentTasker.Client`, шаблон Фасад)

```mermaid
classDiagram
    class Program {
        +Main()
    }
    class ConsoleMenu {
        +ShowTasksAsync()
        +CreateTaskAsync()
        +EditTaskAsync()
        +DeleteTaskAsync()
        +ToggleTaskStatusAsync()
        +SearchTasksAsync()
        +CreateSubjectBatchPlanAsync()
        +ExportIcsAsync()
        +ShowUpcomingTasksAsync()
    }
    class StudentTaskerApiClient {
        +GetSubjectsAsync()
        +GetTasksAsync()
        +CreateTaskAsync()
        +UpdateTaskAsync()
        +DeleteTaskAsync()
        +ToggleTaskStatusAsync()
        +SearchTasksAsync()
        +CreateBatchPlanAsync()
        +ExportIcsAsync()
        +GetUpcomingTasksAsync()
    }
    class ApiResult~T~ {
        +bool IsSuccess
        +int StatusCode
        +T Value
        +ApiError Error
    }
    class ApiError {
        +bool IsStructured
        +string Code
        +string Message
        +string RawBody
    }
    class HttpClient
    class BatchTaskInput
    class TaskClientDto
    class SubjectClientDto
    class BatchPlanClientDto

    Program ..> ConsoleMenu : запускає
    Program ..> StudentTaskerApiClient : створює
    ConsoleMenu ..> StudentTaskerApiClient : викликає операції сервера
    ConsoleMenu ..> ApiResult~T~ : показує результат
    StudentTaskerApiClient ..> HttpClient : надсилає запити
    StudentTaskerApiClient ..> ApiResult~T~ : повертає
    ApiResult~T~ o-- ApiError
    StudentTaskerApiClient ..> BatchTaskInput
    StudentTaskerApiClient ..> TaskClientDto
    StudentTaskerApiClient ..> SubjectClientDto
    StudentTaskerApiClient ..> BatchPlanClientDto
```