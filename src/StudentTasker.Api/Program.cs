using StudentTasker.Api.Contracts;
using StudentTasker.Api.Models;
using StudentTasker.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<InMemoryStore>();
builder.Services.AddSingleton<TaskStatusService>();

var app = builder.Build();

app.MapGet("/api/health", () => Results.Ok(new { status = "ok" }));

// Базове отримання списку завдань (потрібне для ShowTasksAsync у клієнті перед вибором ID)
app.MapGet("/api/tasks", (InMemoryStore store) =>
{
    lock (store.SyncRoot)
    {
        var items = store.Tasks.Select(t =>
        {
            var subjectName = store.Subjects.FirstOrDefault(s => s.Id == t.SubjectId)?.Name ?? "Невідомий предмет";
            return new TaskDto(t.Id, t.SubjectId, subjectName, t.Title, t.Deadline, t.Status);
        }).ToList();

        return Results.Ok(items);
    }
});

// UC-03: Змінити статус завдання (перемикання або явне встановлення статусу)
app.MapPatch("/api/tasks/{id:int}/status", (int id, ChangeTaskStatusRequest? request, TaskStatusService service) =>
{
    var result = request?.NewStatus is not null
        ? service.SetTaskStatus(id, request.NewStatus.Value)
        : service.ToggleTaskStatus(id);

    if (result.Success && result.Task is not null)
        return Results.Ok(result.Task);

    var statusCode = result.ErrorCode == "task_not_found" ? 404 : 400;
    return Results.Json(new ApiError(result.ErrorCode!, result.ErrorMessage!), statusCode: statusCode);
});

app.Run();