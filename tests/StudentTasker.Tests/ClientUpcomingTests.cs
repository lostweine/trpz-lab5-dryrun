using StudentTasker.Tests.Support;
using Xunit;

namespace StudentTasker.Tests;

public sealed class ClientUpcomingTests
{
    private const string TaskJson = """
        {"id":5,"subjectId":1,"subjectName":"ТРПЗ","title":"Лаба 7","deadline":"2026-12-20T10:00:00Z","status":"Pending"}
        """;

    [Fact]
    public async Task UpcomingTasks_SendsDaysQuery_AndPrintsFoundTasks()
    {
        using var server = new FakeApiServer();
        server.OnJson("GET", "/api/tasks/upcoming?days=7", 200, $"[{TaskJson}]");

        var output = await ClientRunner.RunAsync(server.BaseUrl, "9\n7\n0\n");

        Assert.Contains(server.Requests, r => r.Method == "GET" && r.PathAndQuery == "/api/tasks/upcoming?days=7");
        Assert.Contains("Upcoming in 7 day(s): 1", output);
        Assert.Contains("ID: 5 | [Pending] Лаба 7 | Subject: ТРПЗ | Deadline:", output);
    }

    [Fact]
    public async Task UpcomingTasks_WhenServerRejectsDays_PrintsServerError()
    {
        using var server = new FakeApiServer();
        server.OnJson("GET", "/api/tasks/upcoming?days=0", 400,
            """{"code":"invalid_days","message":"Кількість днів має бути від 1 до 30."}""");

        var output = await ClientRunner.RunAsync(server.BaseUrl, "9\n0\n0\n");

        Assert.Contains("[Server Error HTTP 400] (invalid_days): Кількість днів має бути від 1 до 30.", output);
    }

    [Fact]
    public async Task UpcomingTasks_NonNumericDays_DoesNotSendRequest()
    {
        using var server = new FakeApiServer();

        var output = await ClientRunner.RunAsync(server.BaseUrl, "9\nабв\n0\n");

        Assert.Contains("Invalid number of days.", output);
        Assert.Empty(server.Requests);
    }
}
