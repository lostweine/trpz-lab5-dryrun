using System.Net.Http.Json;
using System.Text.Json;
using StudentTasker.Client.Models;

namespace StudentTasker.Client.Api;

public sealed record BatchTaskInput(string? Title, string? Description, DateTime DeadlineUtc);

public sealed class StudentTaskerApiClient(HttpClient http)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<List<SubjectClientDto>> GetSubjectsAsync() =>
        await http.GetFromJsonAsync<List<SubjectClientDto>>("/api/subjects", JsonOptions) ?? [];

    public async Task<List<TaskClientDto>> GetTasksAsync() =>
        await http.GetFromJsonAsync<List<TaskClientDto>>("/api/tasks", JsonOptions) ?? [];

    public async Task<ApiResult<TaskClientDto>> CreateTaskAsync(string? title, int subjectId, DateTime deadlineUtc)
    {
        var payload = new { Title = title, SubjectId = subjectId, Deadline = deadlineUtc };
        using var response = await http.PostAsJsonAsync("/api/tasks", payload);
        return await ReadAsync<TaskClientDto>(response);
    }

    public async Task<ApiResult<TaskClientDto>> UpdateTaskAsync(
        int taskId, string? title, int subjectId, DateTime deadlineUtc)
    {
        var payload = new { Title = title, SubjectId = subjectId, Deadline = deadlineUtc };
        using var response = await http.PutAsJsonAsync($"/api/tasks/{taskId}", payload);
        return await ReadAsync<TaskClientDto>(response);
    }

    public async Task<ApiResult<bool>> DeleteTaskAsync(int taskId)
    {
        using var response = await http.DeleteAsync($"/api/tasks/{taskId}");
        var status = (int)response.StatusCode;
        return response.IsSuccessStatusCode
            ? ApiResult<bool>.Ok(status, true)
            : ApiResult<bool>.Fail(status, await ReadErrorAsync(response));
    }

    public async Task<ApiResult<TaskClientDto>> ToggleTaskStatusAsync(int taskId)
    {
        using var response = await http.PatchAsJsonAsync($"/api/tasks/{taskId}/status", new { });
        return await ReadAsync<TaskClientDto>(response);
    }

    public async Task<ApiResult<List<TaskClientDto>>> SearchTasksAsync(string? keyword, bool onlyOverdue)
    {
        var url = onlyOverdue
            ? "/api/tasks/search?onlyOverdue=true"
            : $"/api/tasks/search?q={Uri.EscapeDataString(keyword ?? string.Empty)}";

        using var response = await http.GetAsync(url);
        return await ReadAsync<List<TaskClientDto>>(response);
    }

    public async Task<ApiResult<BatchPlanClientDto>> CreateBatchPlanAsync(
        string? subjectName, string? teacherName, IReadOnlyList<BatchTaskInput> tasks)
    {
        var payload = new
        {
            SubjectName = subjectName,
            TeacherName = teacherName,
            Tasks = tasks.Select(t => new { t.Title, t.Description, Deadline = t.DeadlineUtc }).ToList()
        };

        using var response = await http.PostAsJsonAsync("/api/subjects/batch-plan", payload);
        return await ReadAsync<BatchPlanClientDto>(response);
    }

    public async Task<ApiResult<byte[]>> ExportIcsAsync()
    {
        using var response = await http.GetAsync("/api/tasks/export/ics");
        var status = (int)response.StatusCode;
        return response.IsSuccessStatusCode
            ? ApiResult<byte[]>.Ok(status, await response.Content.ReadAsByteArrayAsync())
            : ApiResult<byte[]>.Fail(status, await ReadErrorAsync(response));
    }

    public async Task<ApiResult<List<TaskClientDto>>> GetUpcomingTasksAsync(int days)
    {
        using var response = await http.GetAsync($"/api/tasks/upcoming?days={days}");
        return await ReadAsync<List<TaskClientDto>>(response);
    }

    private static async Task<ApiResult<T>> ReadAsync<T>(HttpResponseMessage response)
    {
        var status = (int)response.StatusCode;
        if (!response.IsSuccessStatusCode)
            return ApiResult<T>.Fail(status, await ReadErrorAsync(response));

        var value = await response.Content.ReadFromJsonAsync<T>(JsonOptions);
        return ApiResult<T>.Ok(status, value);
    }

    private static async Task<ApiError> ReadErrorAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        try
        {
            var error = JsonSerializer.Deserialize<ApiErrorClientDto>(body, JsonOptions);
            return new ApiError(true, error?.Code, error?.Message, body);
        }
        catch (JsonException)
        {
            return new ApiError(false, null, null, body);
        }
    }
}
