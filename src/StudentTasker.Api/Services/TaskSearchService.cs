using StudentTasker.Api.Contracts;
using StudentTasker.Api.Repositories;
using TaskStatus = StudentTasker.Api.Models.TaskStatus;

namespace StudentTasker.Api.Services;

public sealed record TaskSearchResult(
    bool Success,
    string? ErrorCode,
    string? ErrorMessage,
    IReadOnlyList<TaskDto> Items);

public sealed class TaskSearchService(ITaskRepository taskRepo, ISubjectRepository subjectRepo)
{
    public TaskSearchResult SearchTasks(string? keyword, bool onlyOverdue = false, DateTime? currentTimeUtc = null)
    {
        if (!onlyOverdue && string.IsNullOrWhiteSpace(keyword))
            return new(false, "empty_query", "Введіть ключове слово для пошуку або увімкніть фільтр прострочених завдань.", []);

        var now = currentTimeUtc ?? DateTime.UtcNow;
        var subjects = subjectRepo.GetAll().ToDictionary(s => s.Id, s => s.Name);
        var trimmed = keyword?.Trim();

        var items = taskRepo.GetAll()
            .Select(t =>
            {
                var effectiveStatus = t.Status == TaskStatus.Pending && t.Deadline < now
                    ? TaskStatus.Overdue
                    : t.Status;
                var subjectName = subjects.GetValueOrDefault(t.SubjectId, "Невідомий предмет");
                return new TaskDto(t.Id, t.SubjectId, subjectName, t.Title, t.Deadline, effectiveStatus);
            })
            .Where(dto => !onlyOverdue || dto.Status == TaskStatus.Overdue)
            .Where(dto => string.IsNullOrEmpty(trimmed) || dto.Title.Contains(trimmed, StringComparison.OrdinalIgnoreCase))
            .OrderBy(dto => dto.Deadline)
            .ToList();

        return new(true, null, null, items);
    }
}