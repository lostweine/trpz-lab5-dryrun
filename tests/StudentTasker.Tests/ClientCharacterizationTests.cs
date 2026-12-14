using System.Globalization;
using System.Text.Json;
using StudentTasker.Tests.Support;
using Xunit;

namespace StudentTasker.Tests;

public sealed class ClientCharacterizationTests
{
    private const string TaskJson = """
        {"id":5,"subjectId":1,"subjectName":"ТРПЗ","title":"Лаба 7","deadline":"2026-12-20T10:00:00Z","status":"Pending"}
        """;

    private static string LocalText(string isoUtc) =>
        DateTime.Parse(isoUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind)
            .ToLocalTime().ToString("yyyy-MM-dd HH:mm");

    [Fact]
    public async Task ViewTasks_SendsGetTasks_AndPrintsTaskLine()
    {
        using var server = new FakeApiServer();
        server.OnJson("GET", "/api/tasks", 200, $"[{TaskJson}]");

        var output = await ClientRunner.RunAsync(server.BaseUrl, "1\n0\n");

        Assert.Contains(server.Requests, r => r.Method == "GET" && r.PathAndQuery == "/api/tasks");
        Assert.Contains(
            $"ID: 5 | [Pending] Лаба 7 | Subject: ТРПЗ (ID:1) | Deadline: {LocalText("2026-12-20T10:00:00Z")}",
            output);
    }

    [Fact]
    public async Task CreateTask_PostsExpectedPayload_AndPrintsCreated()
    {
        using var server = new FakeApiServer();
        server.OnJson("GET", "/api/subjects", 200, """[{"id":1,"name":"ТРПЗ","teacherName":"Викладач"}]""");
        server.OnJson("POST", "/api/tasks", 201, TaskJson);

        var expectedUtc = DateTime.SpecifyKind(new DateTime(2026, 12, 20, 10, 0, 0), DateTimeKind.Local)
            .ToUniversalTime();

        var output = await ClientRunner.RunAsync(
            server.BaseUrl, "2\nЛаба 7\n1\n2026-12-20 10:00\n0\n");

        var post = Assert.Single(server.Requests, r => r.Method == "POST" && r.PathAndQuery == "/api/tasks");
        using var json = JsonDocument.Parse(post.Body);
        Assert.Equal("Лаба 7", json.RootElement.GetProperty("title").GetString());
        Assert.Equal(1, json.RootElement.GetProperty("subjectId").GetInt32());
        Assert.Equal(expectedUtc, json.RootElement.GetProperty("deadline").GetDateTime().ToUniversalTime());

        Assert.Contains("[HTTP 201] Task created!", output);
        Assert.Contains("-> ID: 5, Title: \"Лаба 7\", Subject: ТРПЗ", output);
    }

    [Fact]
    public async Task DeleteTask_WhenServerReturnsError_PrintsServerErrorWithCodeAndMessage()
    {
        using var server = new FakeApiServer();
        server.OnJson("GET", "/api/tasks", 200, "[]");
        server.OnJson("DELETE", "/api/tasks/7", 404,
            """{"code":"task_not_found","message":"Завдання не знайдено."}""");

        var output = await ClientRunner.RunAsync(server.BaseUrl, "4\n7\n0\n");

        Assert.Contains(server.Requests, r => r.Method == "DELETE" && r.PathAndQuery == "/api/tasks/7");
        Assert.Contains("[Server Error HTTP 404] (task_not_found): Завдання не знайдено.", output);
    }

    [Fact]
    public async Task SearchOverdue_UsesOverdueQuery_AndPrintsFoundCount()
    {
        using var server = new FakeApiServer();
        server.OnJson("GET", "/api/tasks/search?onlyOverdue=true", 200, $"[{TaskJson}]");

        var output = await ClientRunner.RunAsync(server.BaseUrl, "6\n2\n0\n");

        Assert.Contains(server.Requests, r => r.PathAndQuery == "/api/tasks/search?onlyOverdue=true");
        Assert.Contains("Found: 1", output);
    }

    [Fact]
    public async Task ToggleStatus_SendsPatchWithEmptyObject_AndPrintsNewStatus()
    {
        using var server = new FakeApiServer();
        server.OnJson("GET", "/api/tasks", 200, "[]");
        server.OnJson("PATCH", "/api/tasks/5/status", 200,
            TaskJson.Replace("Pending", "Completed"));

        var output = await ClientRunner.RunAsync(server.BaseUrl, "5\n5\n0\n");

        var patch = Assert.Single(server.Requests, r => r.Method == "PATCH");
        Assert.Equal("/api/tasks/5/status", patch.PathAndQuery);
        Assert.Equal("{}", patch.Body);
        Assert.Contains("[HTTP 200] Task ID=5 status changed to Completed.", output);
    }

    [Fact]
    public async Task BatchPlan_PostsPayload_AndPrintsSavedPlanWithWarning()
    {
        using var server = new FakeApiServer();
        server.OnJson("POST", "/api/subjects/batch-plan", 201, """
            {"subjectId":3,"subjectName":"Мережі","teacherName":"Іваненко І.І.",
             "tasks":[
               {"id":10,"subjectId":3,"subjectName":"Мережі","title":"Лаба 1","deadline":"2026-12-20T10:00:00Z","status":"Pending"},
               {"id":11,"subjectId":3,"subjectName":"Мережі","title":"Лаба 2","deadline":"2026-12-25T10:00:00Z","status":"Pending"}],
             "warnings":["Високе навантаження"]}
            """);

        var input = "7\nМережі\nІваненко І.І.\n2\n" +
                    "Лаба 1\nопис\n2026-12-20 10:00\n" +
                    "Лаба 2\n\n2026-12-25 10:00\n0\n";

        var output = await ClientRunner.RunAsync(server.BaseUrl, input);

        var post = Assert.Single(server.Requests, r => r.PathAndQuery == "/api/subjects/batch-plan");
        Assert.Equal("POST", post.Method);
        using var json = JsonDocument.Parse(post.Body);
        Assert.Equal("Мережі", json.RootElement.GetProperty("subjectName").GetString());
        Assert.Equal("Іваненко І.І.", json.RootElement.GetProperty("teacherName").GetString());
        var tasks = json.RootElement.GetProperty("tasks");
        Assert.Equal(2, tasks.GetArrayLength());
        Assert.Equal("Лаба 1", tasks[0].GetProperty("title").GetString());
        Assert.Equal("опис", tasks[0].GetProperty("description").GetString());
        Assert.Equal("", tasks[1].GetProperty("description").GetString());

        Assert.Contains("[HTTP 201] Subject 'Мережі' (ID=3) with 2 tasks saved!", output);
        Assert.Contains("[WARNING] Високе навантаження", output);
    }

    [Fact]
    public async Task BatchPlan_WhenServerRejects_PrintsServerError()
    {
        using var server = new FakeApiServer();
        server.OnJson("POST", "/api/subjects/batch-plan", 409,
            """{"code":"duplicate_subject","message":"Предмет уже існує."}""");

        var input = "7\nБази даних\nХтось\n2\n" +
                    "Лаба 1\n\n2026-12-20 10:00\n" +
                    "Лаба 2\n\n2026-12-25 10:00\n0\n";

        var output = await ClientRunner.RunAsync(server.BaseUrl, input);

        Assert.Contains("[Server Error HTTP 409] (duplicate_subject): Предмет уже існує.", output);
        Assert.DoesNotContain("saved!", output);
    }

    [Fact]
    public async Task ExportIcs_SavesServerBytesWithoutBom()
    {
        var workDir = Path.Combine(Path.GetTempPath(), $"st_client_{Guid.NewGuid():N}");
        Directory.CreateDirectory(workDir);
        try
        {
            var ics = "BEGIN:VCALENDAR\r\nEND:VCALENDAR\r\n";
            using var server = new FakeApiServer();
            server.OnBytes("GET", "/api/tasks/export/ics", 200, "text/calendar; charset=utf-8",
                System.Text.Encoding.UTF8.GetBytes(ics));

            var output = await ClientRunner.RunAsync(server.BaseUrl, "8\n0\n", workDir);

            var file = Path.Combine(workDir, "studenttasker.ics");
            Assert.True(File.Exists(file));
            var bytes = await File.ReadAllBytesAsync(file);
            Assert.Equal(System.Text.Encoding.UTF8.GetBytes(ics), bytes);
            Assert.Contains("Saved calendar to:", output);
        }
        finally
        {
            Directory.Delete(workDir, recursive: true);
        }
    }

    [Fact]
    public async Task InvalidTaskCountInBatchPlan_IsRejectedBeforeAnyRequest()
    {
        using var server = new FakeApiServer();

        var output = await ClientRunner.RunAsync(server.BaseUrl, "7\nПредмет\nВикладач\n11\n0\n");

        Assert.Contains("Invalid task count", output);
        Assert.DoesNotContain(server.Requests, r => r.PathAndQuery == "/api/subjects/batch-plan");
    }
}
