using System.Text;
using StudentTasker.Client;
using StudentTasker.Client.Api;

Console.OutputEncoding = Encoding.UTF8;
Console.InputEncoding = Encoding.UTF8;

var baseUrl = Environment.GetEnvironmentVariable("API_BASE_URL") ?? "http://localhost:5009";
using var http = new HttpClient { BaseAddress = new Uri(baseUrl), Timeout = TimeSpan.FromSeconds(10) };
var menu = new ConsoleMenu(new StudentTaskerApiClient(http));

Console.WriteLine("=== StudentTasker CLI ===");
Console.WriteLine($"API URL: {baseUrl}");

while (true)
{
    Console.WriteLine("\nSelect action:");
    Console.WriteLine("1. View all tasks");
    Console.WriteLine("2. [UC-02] Create task with deadline");
    Console.WriteLine("3. [UC-05] Edit task");
    Console.WriteLine("4. [UC-05] Delete task");
    Console.WriteLine("5. [UC-03] Toggle task status (Completed / Pending)");
    Console.WriteLine("6. [US-06 / Sprint 1] Search tasks by title or overdue");
    Console.WriteLine("7. [US-08 / Sprint 2] Create subject batch study plan");
    Console.WriteLine("8. [US-07 / Sprint 2] Export active deadlines to .ics calendar");
    Console.WriteLine("9. [Sprint 3] Show upcoming deadlines");
    Console.WriteLine("0. Exit");
    Console.Write("Your choice: ");

    var choice = Console.ReadLine()?.Trim();
    if (choice == "0") break;

    try
    {
        switch (choice)
        {
            case "1": await menu.ShowTasksAsync(); break;
            case "2": await menu.CreateTaskAsync(); break;
            case "3": await menu.EditTaskAsync(); break;
            case "4": await menu.DeleteTaskAsync(); break;
            case "5": await menu.ToggleTaskStatusAsync(); break;
            case "6": await menu.SearchTasksAsync(); break;
            case "7": await menu.CreateSubjectBatchPlanAsync(); break;
            case "8": await menu.ExportIcsAsync(); break;
            case "9": await menu.ShowUpcomingTasksAsync(); break;
            default: Console.WriteLine("Unknown command (0..9)."); break;
        }
    }
    catch (HttpRequestException ex)
    {
        Console.WriteLine($"[Connection Error] Ensure API server is running: {ex.Message}");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[Error] {ex.Message}");
    }
}
