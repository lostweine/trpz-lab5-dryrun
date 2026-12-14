using StudentTasker.Api.Contracts;
using TaskStatus = StudentTasker.Api.Models.TaskStatus;

namespace StudentTasker.Api.Rules;

public sealed record UpcomingDeadlinesOutcome(
    bool IsAllowed,
    string? ErrorCode,
    string? ErrorMessage,
    IReadOnlyList<TaskDto> Items);

/// <summary>
/// Чисте правило вибірки найближчих дедлайнів: приймає завдання, кількість днів і поточний час,
/// не звертається до БД і HTTP. Дедлайн рівно «зараз» уже не вважається найближчим,
/// а дедлайн рівно через <c>days</c> днів ще входить до вибірки.
/// </summary>
public static class UpcomingDeadlinesRule
{
    public const int MinDays = 1;
    public const int MaxDays = 30;

    public static UpcomingDeadlinesOutcome Select(IEnumerable<TaskDto> tasks, int days, DateTime currentTimeUtc)
    {
        if (days < MinDays || days > MaxDays)
        {
            return new UpcomingDeadlinesOutcome(
                false,
                "invalid_days",
                $"Кількість днів має бути від {MinDays} до {MaxDays}.",
                []);
        }

        var windowEnd = currentTimeUtc.AddDays(days);

        var items = tasks
            .Where(t => t.Status != TaskStatus.Completed)
            .Select(t => (Item: t, DueUtc: StudyWorkloadRule.NormalizeToUtc(t.Deadline)))
            .Where(x => x.DueUtc > currentTimeUtc && x.DueUtc <= windowEnd)
            .OrderBy(x => x.DueUtc)
            .Select(x => x.Item)
            .ToList();

        return new UpcomingDeadlinesOutcome(true, null, null, items);
    }
}
