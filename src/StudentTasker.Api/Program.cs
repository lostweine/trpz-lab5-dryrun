using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using StudentTasker.Api.Contracts;
using StudentTasker.Api.Data;
using StudentTasker.Api.Repositories;
using StudentTasker.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? $"Data Source={StudentTaskerDbContextFactory.GetDefaultDatabasePath()}";

builder.Services.AddDbContext<StudentTaskerDbContext>(options =>
    options.UseSqlite(connectionString));

builder.Services.AddScoped<ISubjectRepository, SqliteSubjectRepository>();
builder.Services.AddScoped<ITaskRepository, SqliteTaskRepository>();
builder.Services.AddScoped<TaskManagementService>();
builder.Services.AddScoped<TaskStatusService>();
builder.Services.AddScoped<TaskSearchService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<StudentTaskerDbContext>();
    db.Database.Migrate();
}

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

app.MapGet("/api/health", () => Results.Ok(new { status = "ok", storage = "sqlite" }));

app.MapGet("/api/subjects", (TaskManagementService service) =>
    Results.Ok(service.GetSubjects()));

app.MapGet("/api/tasks", (TaskManagementService service) =>
    Results.Ok(service.GetTasks()));

app.MapGet("/api/tasks/search", (string? q, bool? onlyOverdue, TaskSearchService searchService) =>
{
    var result = searchService.SearchTasks(q, onlyOverdue ?? false);
    if (result.Success)
        return Results.Ok(result.Items);

    return Results.Json(new ApiError(result.ErrorCode!, result.ErrorMessage!), statusCode: 400);
});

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