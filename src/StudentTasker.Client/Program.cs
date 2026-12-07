using System.Net.Http.Json;
using System.Text.Json;

var baseUrl = Environment.GetEnvironmentVariable("STUDENT_TASKER_API_URL") ?? "http://localhost:5000";
using var http = new HttpClient { BaseAddress = new Uri(baseUrl) };

var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);

while (true)
{
    Console.WriteLine("\n=== StudentTasker ===");
    Console.WriteLine("1. Переглянути список завдань");
    Console.WriteLine("3. [UC-03] Змінити статус завдання (Виконане / Не виконане)");
    Console.WriteLine("0. Вихід");
    Console.Write("Оберіть дію: ");

    var choice = Console.ReadLine()?.Trim();
    switch (choice)
    {
        case "1":
            await ShowTasksAsync();
            break;
        case "3":
            await ToggleTaskStatusAsync();
            break;
        case "0":
            return;
        default:
            Console.WriteLine("Невідома команда. Спробуйте ще раз.");
            break;
    }
}

async Task ShowTasksAsync()
{
    using var response = await http.GetAsync("/api/tasks");
    if (!response.IsSuccessStatusCode)
    {
        await PrintApiErrorAsync(response);
        return;
    }

    var tasks = await response.Content.ReadFromJsonAsync<List<TaskClientDto>>(jsonOptions) ?? [];
    if (tasks.Count == 0)
    {
        Console.WriteLine("Список завдань порожній.");
        return;
    }

    Console.WriteLine("\n--- Список завдань ---");
    foreach (var t in tasks)
    {
        var statusLabel = t.Status == "Completed" ? "Виконане" : "Не виконане";
        Console.WriteLine($"ID={t.Id} | [{statusLabel}] {t.Title} (Предмет: {t.SubjectName}, Дедлайн: {t.Deadline:yyyy-MM-dd})");
    }
}

async Task ToggleTaskStatusAsync()
{
    await ShowTasksAsync();
    Console.Write("\nВведіть ID завдання для зміни статусу (або 'cancel' для скасування): ");
    var rawId = Console.ReadLine()?.Trim();
    if (string.Equals(rawId, "cancel", StringComparison.OrdinalIgnoreCase))
    {
        Console.WriteLine("Зміну статусу скасовано.");
        return;
    }

    if (!int.TryParse(rawId, out var taskId))
    {
        Console.WriteLine("Помилка: некоректний ID завдання.");
        return;
    }

    using var response = await http.PatchAsJsonAsync($"/api/tasks/{taskId}/status", new { });
    if (response.IsSuccessStatusCode)
    {
        var updated = await response.Content.ReadFromJsonAsync<TaskClientDto>(jsonOptions);
        var statusLabel = updated?.Status == "Completed" ? "Виконане" : "Не виконане";
        Console.WriteLine($"[HTTP {(int)response.StatusCode}] Статус завдання ID={taskId} змінено на «{statusLabel}».");
    }
    else
    {
        await PrintApiErrorAsync(response);
    }
}

async Task PrintApiErrorAsync(HttpResponseMessage response)
{
    try
    {
        var error = await response.Content.ReadFromJsonAsync<ApiErrorClientDto>(jsonOptions);
        if (error is not null && !string.IsNullOrWhiteSpace(error.Message))
        {
            Console.WriteLine($"[HTTP {(int)response.StatusCode}] Помилка ({error.Code}): {error.Message}");
            return;
        }
    }
    catch
    {
        // Ігноруємо помилку десеріалізації, якщо відповідь не у форматі ApiError
    }

    Console.WriteLine($"[HTTP {(int)response.StatusCode}] Помилка запиту до сервера.");
}

sealed record TaskClientDto(
    int Id,
    int SubjectId,
    string SubjectName,
    string Title,
    DateTime Deadline,
    string Status);

sealed record ApiErrorClientDto(string Code, string Message);