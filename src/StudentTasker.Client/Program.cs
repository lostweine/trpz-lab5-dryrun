using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

Console.OutputEncoding = Encoding.UTF8;
Console.InputEncoding = Encoding.UTF8;

var baseUrl = Environment.GetEnvironmentVariable("API_BASE_URL") ?? "http://localhost:5009";
using var http = new HttpClient { BaseAddress = new Uri(baseUrl), Timeout = TimeSpan.FromSeconds(10) };

var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);

Console.WriteLine("=== Менеджер студентських дедлайнів (StudentTasker) ===");
Console.WriteLine($"Адреса сервера: {baseUrl}");

while (true)
{
    Console.WriteLine("\nОберіть дію:");
    Console.WriteLine("1. Переглянути список завдань");
    Console.WriteLine("2. [UC-02] Додати завдання з дедлайном");
    Console.WriteLine("3. [UC-05] Редагувати завдання");
    Console.WriteLine("4. [UC-05] Видалити завдання");
    Console.WriteLine("5. [UC-03] Змінити статус завдання (Виконане / Не виконане)");
    Console.WriteLine("6. [US-06 / Sprint 1] Пошук завдань за назвою або прострочені дедлайни");
    Console.WriteLine("0. Вихід");
    Console.Write("Ваш вибір: ");

    var choice = Console.ReadLine()?.Trim();
    if (choice == "0") break;

    try
    {
        switch (choice)
        {
            case "1":
                await ShowTasksAsync();
                break;
            case "2":
                await CreateTaskAsync();
                break;
            case "3":
                await EditTaskAsync();
                break;
            case "4":
                await DeleteTaskAsync();
                break;
            case "5":
                await ToggleTaskStatusAsync();
                break;
            case "6":
                await SearchTasksAsync();
                break;
            default:
                Console.WriteLine("Невідома команда. Оберіть пункт меню від 0 до 6.");
                break;
        }
    }
    catch (HttpRequestException ex)
    {
        Console.WriteLine($"[Помилка з'єднання] Переконайтеся, що сервер запущено: {ex.Message}");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[Помилка] {ex.Message}");
    }
}

async Task ShowSubjectsAsync()
{
    var subjects = await http.GetFromJsonAsync<List<SubjectClientDto>>("/api/subjects", jsonOptions) ?? [];
    Console.WriteLine("\nДоступні навчальні предмети:");
    foreach (var s in subjects)
        Console.WriteLine($"  ID: {s.Id} | {s.Name} ({s.TeacherName})");
}

async Task ShowTasksAsync()
{
    var tasks = await http.GetFromJsonAsync<List<TaskClientDto>>("/api/tasks", jsonOptions) ?? [];
    Console.WriteLine("\n--- Список активних завдань ---");
    if (tasks.Count == 0)
    {
        Console.WriteLine("Список завдань порожній.");
        return;
    }

    foreach (var t in tasks)
    {
        var statusUa = FormatStatus(t.Status);
        Console.WriteLine($"ID: {t.Id} | [{statusUa}] {t.Title} | Предмет: {t.SubjectName} (ID:{t.SubjectId}) | Дедлайн: {t.Deadline.ToLocalTime():yyyy-MM-dd HH:mm}");
    }
}

async Task CreateTaskAsync()
{
    await ShowSubjectsAsync();

    Console.Write("\nВведіть назву завдання (або 'cancel' для скасування): ");
    var title = Console.ReadLine();
    if (string.Equals(title?.Trim(), "cancel", StringComparison.OrdinalIgnoreCase))
    {
        Console.WriteLine("Створення завдання скасовано (сценарій A2).");
        return;
    }

    Console.Write("Введіть ID навчального предмета: ");
    if (!int.TryParse(Console.ReadLine(), out var subjectId))
    {
        Console.WriteLine("Помилка: ID предмета має бути цілим числом.");
        return;
    }

    Console.Write("Введіть дату та час дедлайну (рррр-ММ-дд ГГ:хх, напр. 2026-12-20 18:00): ");
    if (!DateTime.TryParse(Console.ReadLine(), out var localDeadline))
    {
        Console.WriteLine("Помилка: некоректний формат дати.");
        return;
    }

    Console.Write("Зберегти завдання? (y/n): ");
    if (!string.Equals(Console.ReadLine()?.Trim(), "y", StringComparison.OrdinalIgnoreCase))
    {
        Console.WriteLine("Створення скасовано; завдання не збережено (сценарій A2).");
        return;
    }

    var payload = new { Title = title, SubjectId = subjectId, Deadline = localDeadline.ToUniversalTime() };
    using var response = await http.PostAsJsonAsync("/api/tasks", payload);

    await HandleTaskResponseAsync(response, "Завдання успішно створено!");
}

async Task EditTaskAsync()
{
    await ShowTasksAsync();
    Console.Write("\nВведіть ID завдання для редагування (або 'cancel' для скасування): ");
    var rawId = Console.ReadLine()?.Trim();
    if (string.Equals(rawId, "cancel", StringComparison.OrdinalIgnoreCase))
    {
        Console.WriteLine("Редагування скасовано (сценарій A3).");
        return;
    }

    if (!int.TryParse(rawId, out var taskId))
    {
        Console.WriteLine("Помилка: некоректний ID завдання.");
        return;
    }

    await ShowSubjectsAsync();

    Console.Write("Введіть нову назву завдання: ");
    var newTitle = Console.ReadLine();

    Console.Write("Введіть новий ID навчального предмета: ");
    if (!int.TryParse(Console.ReadLine(), out var newSubjectId))
    {
        Console.WriteLine("Помилка: ID предмета має бути цілим числом.");
        return;
    }

    Console.Write("Введіть нову дату дедлайну (рррр-ММ-дд ГГ:хх): ");
    if (!DateTime.TryParse(Console.ReadLine(), out var newLocalDeadline))
    {
        Console.WriteLine("Помилка: некоректний формат дати.");
        return;
    }

    Console.Write("Зберегти зміни? (y/n): ");
    if (!string.Equals(Console.ReadLine()?.Trim(), "y", StringComparison.OrdinalIgnoreCase))
    {
        Console.WriteLine("Редагування скасовано; попередні дані залишилися незмінними (сценарій A3).");
        return;
    }

    var payload = new { Title = newTitle, SubjectId = newSubjectId, Deadline = newLocalDeadline.ToUniversalTime() };
    using var response = await http.PutAsJsonAsync($"/api/tasks/{taskId}", payload);

    await HandleTaskResponseAsync(response, "Дані завдання успішно оновлено!");
}

async Task DeleteTaskAsync()
{
    await ShowTasksAsync();
    Console.Write("\nВведіть ID завдання для видалення (або 'cancel' для скасування): ");
    var rawId = Console.ReadLine()?.Trim();
    if (string.Equals(rawId, "cancel", StringComparison.OrdinalIgnoreCase))
    {
        Console.WriteLine("Видалення скасовано.");
        return;
    }

    if (!int.TryParse(rawId, out var taskId))
    {
        Console.WriteLine("Помилка: некоректний ID завдання.");
        return;
    }

    using var response = await http.DeleteAsync($"/api/tasks/{taskId}");
    if (response.IsSuccessStatusCode)
    {
        Console.WriteLine($"[HTTP {(int)response.StatusCode}] Завдання ID={taskId} видалено зі списку (сценарій A1).");
    }
    else
    {
        await PrintApiErrorAsync(response);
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
        var statusLabel = FormatStatus(updated?.Status);
        Console.WriteLine($"[HTTP {(int)response.StatusCode}] Статус завдання ID={taskId} змінено на «{statusLabel}».");
    }
    else
    {
        await PrintApiErrorAsync(response);
    }
}

async Task SearchTasksAsync()
{
    Console.WriteLine("\n--- Пошук завдань (Sprint 1 / US-06) ---");
    Console.WriteLine("1. Пошук за ключовим словом у назві");
    Console.WriteLine("2. Показати лише прострочені завдання (Overdue)");
    Console.Write("Оберіть режим: ");
    var mode = Console.ReadLine()?.Trim();

    string url;
    if (mode == "2")
    {
        url = "/api/tasks/search?onlyOverdue=true";
    }
    else
    {
        Console.Write("Введіть ключове слово (напр. 'Лабораторна'): ");
        var q = Console.ReadLine()?.Trim() ?? string.Empty;
        url = $"/api/tasks/search?q={Uri.EscapeDataString(q)}";
    }

    using var response = await http.GetAsync(url);
    if (!response.IsSuccessStatusCode)
    {
        await PrintApiErrorAsync(response);
        return;
    }

    var found = await response.Content.ReadFromJsonAsync<List<TaskClientDto>>(jsonOptions) ?? [];
    if (found.Count == 0)
    {
        Console.WriteLine("За вашим запитом завдань не знайдено.");
        return;
    }

    Console.WriteLine($"Знайдено завдань: {found.Count}");
    foreach (var t in found)
    {
        var statusUa = FormatStatus(t.Status);
        Console.WriteLine($"ID: {t.Id} | [{statusUa}] {t.Title} | Предмет: {t.SubjectName} | Дедлайн: {t.Deadline.ToLocalTime():yyyy-MM-dd HH:mm}");
    }
}

async Task HandleTaskResponseAsync(HttpResponseMessage response, string successMessage)
{
    if (response.IsSuccessStatusCode)
    {
        var task = await response.Content.ReadFromJsonAsync<TaskClientDto>(jsonOptions);
        Console.WriteLine($"[HTTP {(int)response.StatusCode}] {successMessage}");
        if (task is not null)
        {
            Console.WriteLine($"  -> ID: {task.Id}, Назва: \"{task.Title}\", Предмет: {task.SubjectName}, Дедлайн: {task.Deadline.ToLocalTime():yyyy-MM-dd HH:mm}, Статус: {task.Status}");
        }
    }
    else
    {
        await PrintApiErrorAsync(response);
    }
}

async Task PrintApiErrorAsync(HttpResponseMessage response)
{
    var body = await response.Content.ReadAsStringAsync();
    try
    {
        var err = JsonSerializer.Deserialize<ApiErrorClientDto>(body, jsonOptions);
        Console.WriteLine($"[Відмова сервера HTTP {(int)response.StatusCode}] ({err?.Code}): {err?.Message}");
    }
    catch
    {
        Console.WriteLine($"[Відмова сервера HTTP {(int)response.StatusCode}] {body}");
    }
}

static string FormatStatus(string? status) => status switch
{
    "Completed" => "Виконане",
    "Overdue" => "Прострочене",
    _ => "Не виконане"
};

sealed record SubjectClientDto(int Id, string Name, string TeacherName);
sealed record TaskClientDto(int Id, int SubjectId, string SubjectName, string Title, DateTime Deadline, string Status);
sealed record ApiErrorClientDto(string Code, string Message);