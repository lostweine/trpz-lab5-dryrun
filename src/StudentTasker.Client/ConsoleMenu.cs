using System.Globalization;
using StudentTasker.Client.Api;
using StudentTasker.Client.Models;

namespace StudentTasker.Client;

public sealed class ConsoleMenu(StudentTaskerApiClient api)
{
    public async Task ShowTasksAsync()
    {
        var tasks = await api.GetTasksAsync();
        Console.WriteLine("\n--- Tasks ---");
        if (tasks.Count == 0) { Console.WriteLine("No tasks found."); return; }
        foreach (var t in tasks)
            Console.WriteLine($"ID: {t.Id} | [{t.Status}] {t.Title} | Subject: {t.SubjectName} (ID:{t.SubjectId}) | Deadline: {FormatLocal(t.Deadline)}");
    }

    public async Task CreateTaskAsync()
    {
        await ShowSubjectsAsync();
        Console.Write("\nTask title (or 'cancel'): ");
        var title = Console.ReadLine();
        if (string.Equals(title?.Trim(), "cancel", StringComparison.OrdinalIgnoreCase)) return;

        Console.Write("Subject ID: ");
        if (!int.TryParse(Console.ReadLine(), out var subjectId)) { Console.WriteLine("Invalid Subject ID."); return; }

        Console.Write("Deadline (yyyy-MM-dd HH:mm): ");
        if (!TryReadLocalDateTime(out var localDeadline)) { Console.WriteLine("Invalid date format."); return; }

        var result = await api.CreateTaskAsync(title, subjectId, localDeadline.ToUniversalTime());
        PrintTaskResult(result, "Task created!");
    }

    public async Task EditTaskAsync()
    {
        await ShowTasksAsync();
        if (!TryReadTaskId("\nTask ID to edit (or 'cancel'): ", out var taskId)) return;

        await ShowSubjectsAsync();
        Console.Write("New title: ");
        var newTitle = Console.ReadLine();

        Console.Write("New Subject ID: ");
        if (!int.TryParse(Console.ReadLine(), out var newSubjectId)) { Console.WriteLine("Invalid Subject ID."); return; }

        Console.Write("New Deadline (yyyy-MM-dd HH:mm): ");
        if (!TryReadLocalDateTime(out var newLocalDeadline)) { Console.WriteLine("Invalid date format."); return; }

        var result = await api.UpdateTaskAsync(taskId, newTitle, newSubjectId, newLocalDeadline.ToUniversalTime());
        PrintTaskResult(result, "Task updated!");
    }

    public async Task DeleteTaskAsync()
    {
        await ShowTasksAsync();
        if (!TryReadTaskId("\nTask ID to delete (or 'cancel'): ", out var taskId)) return;

        var result = await api.DeleteTaskAsync(taskId);
        if (result.IsSuccess)
            Console.WriteLine($"[HTTP {result.StatusCode}] Task ID={taskId} deleted.");
        else
            PrintApiError(result);
    }

    public async Task ToggleTaskStatusAsync()
    {
        await ShowTasksAsync();
        if (!TryReadTaskId("\nTask ID to toggle status (or 'cancel'): ", out var taskId)) return;

        var result = await api.ToggleTaskStatusAsync(taskId);
        if (result.IsSuccess)
            Console.WriteLine($"[HTTP {result.StatusCode}] Task ID={taskId} status changed to {result.Value?.Status}.");
        else
            PrintApiError(result);
    }

    public async Task SearchTasksAsync()
    {
        Console.WriteLine("\n--- Search Tasks (Sprint 1 / US-06) ---");
        Console.WriteLine("1. Search by keyword");
        Console.WriteLine("2. Overdue tasks only");
        Console.Write("Mode: ");
        var mode = Console.ReadLine()?.Trim();

        string? keyword = null;
        var onlyOverdue = mode == "2";
        if (!onlyOverdue)
        {
            Console.Write("Keyword: ");
            keyword = Console.ReadLine()?.Trim() ?? string.Empty;
        }

        var result = await api.SearchTasksAsync(keyword, onlyOverdue);
        if (!result.IsSuccess) { PrintApiError(result); return; }

        PrintFoundTasks(result.Value ?? [], "Found");
    }

    public async Task CreateSubjectBatchPlanAsync()
    {
        Console.WriteLine("\n--- Batch Subject Study Plan (Sprint 2 / US-08) ---");
        Console.Write("New subject name: ");
        var subjectName = Console.ReadLine();

        Console.Write("Teacher name: ");
        var teacherName = Console.ReadLine();

        Console.Write("Number of tasks (2..10): ");
        if (!int.TryParse(Console.ReadLine(), out var count) || count < 2 || count > 10)
        {
            Console.WriteLine("Invalid task count: enter a number from 2 to 10.");
            return;
        }

        var items = new List<BatchTaskInput>();
        for (var i = 1; i <= count; i++)
        {
            Console.Write($"  Task #{i} title: ");
            var title = Console.ReadLine();

            Console.Write($"  Task #{i} description (optional): ");
            var desc = Console.ReadLine();

            Console.Write($"  Task #{i} deadline (yyyy-MM-dd HH:mm): ");
            if (!TryReadLocalDateTime(out var deadline))
            {
                Console.WriteLine("Invalid date format.");
                return;
            }

            items.Add(new BatchTaskInput(title, desc, deadline.ToUniversalTime()));
        }

        var result = await api.CreateBatchPlanAsync(subjectName, teacherName, items);
        if (!result.IsSuccess)
        {
            PrintApiError(result);
            return;
        }

        var created = result.Value;
        Console.WriteLine($"[HTTP {result.StatusCode}] Subject '{created?.SubjectName}' (ID={created?.SubjectId}) with {created?.Tasks.Count} tasks saved!");
        if (created?.Warnings is { Count: > 0 })
        {
            foreach (var w in created.Warnings)
                Console.WriteLine($"  [WARNING] {w}");
        }
    }

    public async Task ExportIcsAsync()
    {
        Console.WriteLine("\n--- Export Deadlines to .ics (Sprint 2 / US-07) ---");
        var result = await api.ExportIcsAsync();
        if (!result.IsSuccess) { PrintApiError(result); return; }

        var filePath = Path.Combine(Environment.CurrentDirectory, "studenttasker.ics");
        await File.WriteAllBytesAsync(filePath, result.Value ?? []);
        Console.WriteLine($"[HTTP {result.StatusCode}] Saved calendar to: {filePath}");
    }

    public async Task ShowUpcomingTasksAsync()
    {
        Console.WriteLine("\n--- Upcoming deadlines (Sprint 3) ---");
        Console.Write("Days ahead (1..30): ");
        if (!int.TryParse(Console.ReadLine(), out var days)) { Console.WriteLine("Invalid number of days."); return; }

        var result = await api.GetUpcomingTasksAsync(days);
        if (!result.IsSuccess) { PrintApiError(result); return; }

        PrintFoundTasks(result.Value ?? [], $"Upcoming in {days} day(s)");
    }

    private async Task ShowSubjectsAsync()
    {
        var subjects = await api.GetSubjectsAsync();
        Console.WriteLine("\nAvailable subjects:");
        foreach (var s in subjects)
            Console.WriteLine($"  ID: {s.Id} | {s.Name} ({s.TeacherName})");
    }

    private static void PrintFoundTasks(List<TaskClientDto> tasks, string label)
    {
        Console.WriteLine($"{label}: {tasks.Count}");
        foreach (var t in tasks)
            Console.WriteLine($"ID: {t.Id} | [{t.Status}] {t.Title} | Subject: {t.SubjectName} | Deadline: {FormatLocal(t.Deadline)}");
    }

    private static void PrintTaskResult(ApiResult<TaskClientDto> result, string successMessage)
    {
        if (!result.IsSuccess) { PrintApiError(result); return; }

        Console.WriteLine($"[HTTP {result.StatusCode}] {successMessage}");
        var task = result.Value;
        if (task is not null)
            Console.WriteLine($"  -> ID: {task.Id}, Title: \"{task.Title}\", Subject: {task.SubjectName}, Deadline: {FormatLocal(task.Deadline)}, Status: {task.Status}");
    }

    private static void PrintApiError<T>(ApiResult<T> result)
    {
        var error = result.Error!;
        Console.WriteLine(error.IsStructured
            ? $"[Server Error HTTP {result.StatusCode}] ({error.Code}): {error.Message}"
            : $"[Server Error HTTP {result.StatusCode}] {error.RawBody}");
    }

    private static string FormatLocal(DateTime deadline) => deadline.ToLocalTime().ToString("yyyy-MM-dd HH:mm");

    private static bool TryReadTaskId(string prompt, out int taskId)
    {
        Console.Write(prompt);
        var rawId = Console.ReadLine()?.Trim();
        taskId = 0;
        if (string.Equals(rawId, "cancel", StringComparison.OrdinalIgnoreCase)) return false;
        if (!int.TryParse(rawId, out taskId)) { Console.WriteLine("Invalid Task ID."); return false; }
        return true;
    }

    private static bool TryReadLocalDateTime(out DateTime value) =>
        DateTime.TryParseExact(
            Console.ReadLine()?.Trim(),
            "yyyy-MM-dd HH:mm",
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeLocal,
            out value);
}
