
using System.Text.Json;
using System.Text.Json.Serialization;
using StudentTasker.Api.Contracts;
using StudentTasker.Api.Models;
using StudentTasker.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services.AddSingleton<InMemoryStore>();
builder.Services.AddSingleton<TaskManagementService>();
builder.Services.AddSingleton<TaskStatusService>();

var app = builder.Build();

app.Use(async (context, next) =>
{
    try
    {
        await next(context);
    }
    catch (BadHttpRequestException)
    {
        context.Response.StatusCode = 400;
        await context.Response.WriteAsJsonAsync(
            new ApiError("invalid_request", "Некоректний формат тіла запиту (очікується JSON)."));
    }
    catch (JsonException)
    {
        context.Response.StatusCode = 400;
        await context.Response.WriteAsJsonAsync(
            new ApiError("invalid_json", "Помилка розбору JSON-даних."));
    }
});

app.MapGet("/api/health", () => Results.Ok(new { status = "ok" }));

app.MapGet("/api/subjects", (TaskManagementService service) =>
    Results.Ok(service.GetSubjects()));

app.MapGet("/api/tasks", (TaskManagementService service) =>
    Results.Ok(service.GetTasks()));

app.MapPost("/api/tasks", (CreateTaskRequest request, TaskManagementService service) =>
{
    var result = service.CreateTask(request);
    if (result.Success && result.Task is not null)
        return Results.Created($"/api/tasks/{result.Task.Id}", result.Task);

    var statusCode = result.ErrorCode == "subject_not_found" ? 404 : 400;
    return Results.Json(new ApiError(result.ErrorCode!, result.ErrorMessage!), statusCode: statusCode);
});

app.MapPut("/api/tasks/{id:int}", (int id, UpdateTaskRequest request, TaskManagementService service) =>
{
    var result = service.UpdateTask(id, request);
    if (result.Success && result.Task is not null)
        return Results.Ok(result.Task);

    var statusCode = result.ErrorCode is "task_not_found" or "subject_not_found" ? 404 : 400;
    return Results.Json(new ApiError(result.ErrorCode!, result.ErrorMessage!), statusCode: statusCode);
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

app.MapDelete("/api/tasks/{id:int}", (int id, TaskManagementService service) =>
{
    var result = service.DeleteTask(id);
    if (result.Success)
        return Results.NoContent();

    return Results.Json(new ApiError(result.ErrorCode!, result.ErrorMessage!), statusCode: 404);
});

app.Run();
