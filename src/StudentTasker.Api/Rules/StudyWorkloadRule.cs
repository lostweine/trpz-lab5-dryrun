using StudentTasker.Api.Contracts;

namespace StudentTasker.Api.Rules;

public sealed record WorkloadValidationOutcome(
    bool IsAllowed,
    string? ErrorCode,
    string? ErrorMessage,
    IReadOnlyList<string> Warnings);

public static class StudyWorkloadRule
{
    public const int MinTasksPerBatch = 2;
    public const int MaxTasksPerBatch = 10;
    public const int MaxSpanDays = 120;
    public const int OverloadWindowDays = 7;
    public const int OverloadThresholdCount = 3;

    public static WorkloadValidationOutcome Evaluate(
        string? subjectName,
        string? teacherName,
        IReadOnlyList<BatchTaskItemInput>? tasks,
        DateTime currentTimeUtc)
    {
        if (string.IsNullOrWhiteSpace(subjectName))
            return Reject("empty_subject_name", "Назва навчального предмета не може бути порожньою.");

        if (string.IsNullOrWhiteSpace(teacherName))
            return Reject("empty_teacher_name", "ПІБ викладача не може бути порожнім.");

        if (tasks is null || tasks.Count < MinTasksPerBatch)
            return Reject("too_few_tasks", $"Пакетний план повинен містити щонайменше {MinTasksPerBatch} завдання.");

        if (tasks.Count > MaxTasksPerBatch)
            return Reject("too_many_tasks", $"Пакетний план не може містити більше {MaxTasksPerBatch} завдань за один раз.");

        var normalizedDeadlines = new List<DateTime>(tasks.Count);
        foreach (var item in tasks)
        {
            if (string.IsNullOrWhiteSpace(item.Title))
                return Reject("empty_task_title", "Назва кожного завдання в пакеті має бути заповненою.");

            if (item.Deadline == default || NormalizeToUtc(item.Deadline) <= currentTimeUtc)
                return Reject("invalid_deadline", $"Дедлайн завдання «{item.Title.Trim()}» має бути в майбутньому.");

            normalizedDeadlines.Add(NormalizeToUtc(item.Deadline));
        }

        normalizedDeadlines.Sort();
        var totalSpanDays = (normalizedDeadlines[^1] - normalizedDeadlines[0]).TotalDays;
        if (totalSpanDays > MaxSpanDays)
            return Reject("span_too_large", $"Період між першим і останнім дедлайном перевищує {MaxSpanDays} днів.");

        var warnings = new List<string>();
        if (HasWeeklyOverload(normalizedDeadlines))
        {
            warnings.Add($"Високе навчальне навантаження: заплановано понад {OverloadThresholdCount} дедлайни в межах {OverloadWindowDays} днів.");
        }

        return new WorkloadValidationOutcome(true, null, null, warnings);
    }

    // Unspecified (наприклад, JSON без «Z») вважаємо UTC, щоб результат правила
    // не залежав від часового поясу машини, на якій запущено сервер.
    public static DateTime NormalizeToUtc(DateTime value) =>
        value.Kind == DateTimeKind.Unspecified
            ? DateTime.SpecifyKind(value, DateTimeKind.Utc)
            : value.ToUniversalTime();

    private static bool HasWeeklyOverload(IReadOnlyList<DateTime> sortedDeadlinesUtc)
    {
        for (var i = 0; i < sortedDeadlinesUtc.Count; i++)
        {
            var windowEnd = sortedDeadlinesUtc[i].AddDays(OverloadWindowDays);
            var countInWindow = sortedDeadlinesUtc.Count(d => d >= sortedDeadlinesUtc[i] && d <= windowEnd);
            if (countInWindow > OverloadThresholdCount)
                return true;
        }
        return false;
    }

    private static WorkloadValidationOutcome Reject(string code, string message) =>
        new(false, code, message, []);
}
