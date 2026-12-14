using System.Net;
using System.Text;
using System.Text.Json;
using StudentTasker.Client.Api;
using Xunit;

namespace StudentTasker.Tests;

public sealed class StudentTaskerApiClientTests
{
    private const string TaskJson = """
        {"id":5,"subjectId":1,"subjectName":"ТРПЗ","title":"Лаба 7","deadline":"2026-12-20T10:00:00Z","status":"Pending"}
        """;

    private sealed record Call(HttpMethod Method, string PathAndQuery, string? Body);

    private sealed class StubHandler(HttpStatusCode status, string body, string contentType = "application/json")
        : HttpMessageHandler
    {
        public List<Call> Calls { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var requestBody = request.Content is null
                ? null
                : await request.Content.ReadAsStringAsync(cancellationToken);
            Calls.Add(new Call(request.Method, request.RequestUri!.PathAndQuery, requestBody));

            return new HttpResponseMessage(status)
            {
                Content = new StringContent(body, Encoding.UTF8, contentType)
            };
        }
    }

    private static (StudentTaskerApiClient Client, StubHandler Handler) Create(
        HttpStatusCode status, string body, string contentType = "application/json")
    {
        var handler = new StubHandler(status, body, contentType);
        var http = new HttpClient(handler) { BaseAddress = new Uri("http://localhost:5009") };
        return (new StudentTaskerApiClient(http), handler);
    }

    [Fact]
    public async Task GetTasksAsync_SendsGetToTasks_ReturnsParsedList()
    {
        var (client, handler) = Create(HttpStatusCode.OK, $"[{TaskJson}]");
        var tasks = await client.GetTasksAsync();
        var call = Assert.Single(handler.Calls);
        Assert.Equal(HttpMethod.Get, call.Method);
        Assert.Equal("/api/tasks", call.PathAndQuery);
        var task = Assert.Single(tasks);
        Assert.Equal(5, task.Id);
        Assert.Equal("Лаба 7", task.Title);
        Assert.Equal("Pending", task.Status);
    }

    [Fact]
    public async Task CreateTaskAsync_PostsExpectedPayload_ReturnsCreatedTask()
    {
        var (client, handler) = Create(HttpStatusCode.Created, TaskJson);
        var deadline = new DateTime(2026, 12, 20, 10, 0, 0, DateTimeKind.Utc);
        var result = await client.CreateTaskAsync("Лаба 7", 1, deadline);
        var call = Assert.Single(handler.Calls);
        Assert.Equal(HttpMethod.Post, call.Method);
        Assert.Equal("/api/tasks", call.PathAndQuery);
        using var json = JsonDocument.Parse(call.Body!);
        Assert.Equal("Лаба 7", json.RootElement.GetProperty("title").GetString());
        Assert.Equal(1, json.RootElement.GetProperty("subjectId").GetInt32());
        Assert.Equal(deadline, json.RootElement.GetProperty("deadline").GetDateTime().ToUniversalTime());
        Assert.True(result.IsSuccess);
        Assert.Equal(201, result.StatusCode);
        Assert.Equal(5, result.Value!.Id);
    }

    [Fact]
    public async Task UpdateTaskAsync_SendsPutToTaskUrl()
    {
        var (client, handler) = Create(HttpStatusCode.OK, TaskJson);
        var result = await client.UpdateTaskAsync(5, "Нова назва", 2, DateTime.UtcNow);
        var call = Assert.Single(handler.Calls);
        Assert.Equal(HttpMethod.Put, call.Method);
        Assert.Equal("/api/tasks/5", call.PathAndQuery);
        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task DeleteTaskAsync_NotFound_ReturnsStructuredError()
    {
        var (client, handler) = Create(
            HttpStatusCode.NotFound, """{"code":"task_not_found","message":"Завдання не знайдено."}""");
        var result = await client.DeleteTaskAsync(7);
        var call = Assert.Single(handler.Calls);
        Assert.Equal(HttpMethod.Delete, call.Method);
        Assert.Equal("/api/tasks/7", call.PathAndQuery);
        Assert.False(result.IsSuccess);
        Assert.Equal(404, result.StatusCode);
        Assert.True(result.Error!.IsStructured);
        Assert.Equal("task_not_found", result.Error.Code);
        Assert.Equal("Завдання не знайдено.", result.Error.Message);
    }

    [Fact]
    public async Task ToggleTaskStatusAsync_SendsPatchWithEmptyObject()
    {
        var (client, handler) = Create(HttpStatusCode.OK, TaskJson);
        var result = await client.ToggleTaskStatusAsync(3);
        var call = Assert.Single(handler.Calls);
        Assert.Equal(HttpMethod.Patch, call.Method);
        Assert.Equal("/api/tasks/3/status", call.PathAndQuery);
        Assert.Equal("{}", call.Body);
        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task SearchTasksAsync_Keyword_EscapesQueryString()
    {
        var (client, handler) = Create(HttpStatusCode.OK, "[]");
        await client.SearchTasksAsync("лаба 1&2", onlyOverdue: false);
        var call = Assert.Single(handler.Calls);
        Assert.Equal($"/api/tasks/search?q={Uri.EscapeDataString("лаба 1&2")}", call.PathAndQuery);
    }

    [Fact]
    public async Task SearchTasksAsync_OnlyOverdue_UsesOverdueQuery()
    {
        var (client, handler) = Create(HttpStatusCode.OK, "[]");
        await client.SearchTasksAsync(null, onlyOverdue: true);
        Assert.Equal("/api/tasks/search?onlyOverdue=true", Assert.Single(handler.Calls).PathAndQuery);
    }

    [Fact]
    public async Task CreateBatchPlanAsync_PostsPlanPayload()
    {
        var (client, handler) = Create(HttpStatusCode.Created, """
            {"subjectId":3,"subjectName":"Мережі","teacherName":"Іваненко І.І.","tasks":[],"warnings":["Увага"]}
            """);
        var tasks = new List<BatchTaskInput>
        {
            new("Лаба 1", "опис", new DateTime(2026, 12, 20, 10, 0, 0, DateTimeKind.Utc)),
            new("Лаба 2", "", new DateTime(2026, 12, 25, 10, 0, 0, DateTimeKind.Utc))
        };
        var result = await client.CreateBatchPlanAsync("Мережі", "Іваненко І.І.", tasks);
        var call = Assert.Single(handler.Calls);
        Assert.Equal(HttpMethod.Post, call.Method);
        Assert.Equal("/api/subjects/batch-plan", call.PathAndQuery);
        using var json = JsonDocument.Parse(call.Body!);
        Assert.Equal("Мережі", json.RootElement.GetProperty("subjectName").GetString());
        var sent = json.RootElement.GetProperty("tasks");
        Assert.Equal(2, sent.GetArrayLength());
        Assert.Equal("опис", sent[0].GetProperty("description").GetString());
        Assert.True(result.IsSuccess);
        Assert.Equal(new[] { "Увага" }, result.Value!.Warnings);
    }

    [Fact]
    public async Task CreateBatchPlanAsync_ErrorWithNonJsonBody_ReturnsRawBody()
    {
        var (client, _) = Create(HttpStatusCode.InternalServerError, "oops", "text/plain");
        var result = await client.CreateBatchPlanAsync("Предмет", "Викладач", []);
        Assert.False(result.IsSuccess);
        Assert.Equal(500, result.StatusCode);
        Assert.False(result.Error!.IsStructured);
        Assert.Equal("oops", result.Error.RawBody);
    }

    [Fact]
    public async Task ExportIcsAsync_ReturnsServerBytesUnchanged()
    {
        var ics = "BEGIN:VCALENDAR\r\nEND:VCALENDAR\r\n";
        var (client, handler) = Create(HttpStatusCode.OK, ics, "text/calendar");
        var result = await client.ExportIcsAsync();
        Assert.Equal("/api/tasks/export/ics", Assert.Single(handler.Calls).PathAndQuery);
        Assert.True(result.IsSuccess);
        Assert.Equal(Encoding.UTF8.GetBytes(ics), result.Value);
    }

    [Fact]
    public async Task GetUpcomingTasksAsync_SendsDaysQuery_ReturnsParsedList()
    {
        var (client, handler) = Create(HttpStatusCode.OK, $"[{TaskJson}]");
        var result = await client.GetUpcomingTasksAsync(7);
        var call = Assert.Single(handler.Calls);
        Assert.Equal(HttpMethod.Get, call.Method);
        Assert.Equal("/api/tasks/upcoming?days=7", call.PathAndQuery);
        Assert.True(result.IsSuccess);
        Assert.Single(result.Value!);
    }

    [Fact]
    public async Task GetUpcomingTasksAsync_InvalidDays_ReturnsServerError()
    {
        var (client, _) = Create(
            HttpStatusCode.BadRequest, """{"code":"invalid_days","message":"Кількість днів має бути від 1 до 30."}""");
        var result = await client.GetUpcomingTasksAsync(0);
        Assert.False(result.IsSuccess);
        Assert.Equal("invalid_days", result.Error!.Code);
    }
}
