using StudentTasker.Api.Contracts;
using StudentTasker.Api.Rules;
using Xunit;
using TaskStatus = StudentTasker.Api.Models.TaskStatus;

namespace StudentTasker.Tests;

public sealed class UpcomingDeadlinesRuleTests
{
    private static readonly DateTime FixedNow = new(2026, 12, 10, 10, 0, 0, DateTimeKind.Utc);

    private static TaskDto Item(int id, DateTime deadline, TaskStatus status = TaskStatus.Pending) =>
        new(id, 1, "ТРПЗ", $"Завдання {id}", deadline, status);

    private static int[] Ids(UpcomingDeadlinesOutcome outcome) => outcome.Items.Select(t => t.Id).ToArray();

    [Fact]
    public void Select_NormalCase_ReturnsTasksInWindowSortedByDeadline()
    {
        // Підготовка: вікно 7 днів; завдання 3 лежить поза вікном, завдання 4 виконане
        var tasks = new List<TaskDto>
        {
            Item(1, FixedNow.AddDays(5)),
            Item(2, FixedNow.AddDays(2)),
            Item(3, FixedNow.AddDays(10)),
            Item(4, FixedNow.AddDays(1), TaskStatus.Completed)
        };

        // Дія
        var result = UpcomingDeadlinesRule.Select(tasks, 7, FixedNow);

        // Перевірка: спершу найближче (2), потім 1
        Assert.True(result.IsAllowed);
        Assert.Equal(new[] { 2, 1 }, Ids(result));
    }

    [Fact]
    public void Select_DeadlineExactlyAtWindowEnd_IsIncluded()
    {
        // Підготовка
        var tasks = new List<TaskDto> { Item(1, FixedNow.AddDays(7)) };

        // Дія
        var result = UpcomingDeadlinesRule.Select(tasks, 7, FixedNow);

        // Перевірка
        Assert.Equal(new[] { 1 }, Ids(result));
    }

    [Fact]
    public void Select_DeadlineOneMinuteAfterWindowEnd_IsExcluded()
    {
        // Підготовка
        var tasks = new List<TaskDto> { Item(1, FixedNow.AddDays(7).AddMinutes(1)) };

        // Дія
        var result = UpcomingDeadlinesRule.Select(tasks, 7, FixedNow);

        // Перевірка
        Assert.True(result.IsAllowed);
        Assert.Empty(result.Items);
    }

    [Fact]
    public void Select_DeadlineEqualToNow_IsExcluded()
    {
        // Підготовка
        var tasks = new List<TaskDto> { Item(1, FixedNow) };

        // Дія
        var result = UpcomingDeadlinesRule.Select(tasks, 7, FixedNow);

        // Перевірка
        Assert.Empty(result.Items);
    }

    [Fact]
    public void Select_DeadlineOneSecondInFuture_IsIncluded()
    {
        // Підготовка
        var tasks = new List<TaskDto> { Item(1, FixedNow.AddSeconds(1)) };

        // Дія
        var result = UpcomingDeadlinesRule.Select(tasks, 7, FixedNow);

        // Перевірка
        Assert.Equal(new[] { 1 }, Ids(result));
    }

    [Fact]
    public void Select_OverdueAndCompletedTasks_AreExcluded()
    {
        // Підготовка
        var tasks = new List<TaskDto>
        {
            Item(1, FixedNow.AddDays(-1), TaskStatus.Overdue),
            Item(2, FixedNow.AddDays(2), TaskStatus.Completed),
            Item(3, FixedNow.AddDays(3))
        };

        // Дія
        var result = UpcomingDeadlinesRule.Select(tasks, 7, FixedNow);

        // Перевірка
        Assert.Equal(new[] { 3 }, Ids(result));
    }

    [Fact]
    public void Select_UnspecifiedKindDeadline_IsTreatedAsUtc()
    {
        // Підготовка: значення з БД приходять із Kind = Unspecified
        var unspecified = DateTime.SpecifyKind(FixedNow.AddDays(2), DateTimeKind.Unspecified);
        var tasks = new List<TaskDto> { Item(1, unspecified) };

        // Дія
        var result = UpcomingDeadlinesRule.Select(tasks, 7, FixedNow);

        // Перевірка
        Assert.Equal(new[] { 1 }, Ids(result));
    }

    [Fact]
    public void Select_EmptyList_ReturnsEmptySuccess()
    {
        // Дія
        var result = UpcomingDeadlinesRule.Select([], 7, FixedNow);

        // Перевірка
        Assert.True(result.IsAllowed);
        Assert.Empty(result.Items);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(30)]
    public void Select_DaysOnAllowedBoundary_IsAllowed(int days)
    {
        // Дія
        var result = UpcomingDeadlinesRule.Select([], days, FixedNow);

        // Перевірка
        Assert.True(result.IsAllowed);
        Assert.Null(result.ErrorCode);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(31)]
    public void Select_DaysOutsideRange_RejectsWithInvalidDays(int days)
    {
        // Підготовка
        var tasks = new List<TaskDto> { Item(1, FixedNow.AddDays(2)) };

        // Дія
        var result = UpcomingDeadlinesRule.Select(tasks, days, FixedNow);

        // Перевірка
        Assert.False(result.IsAllowed);
        Assert.Equal("invalid_days", result.ErrorCode);
        Assert.Empty(result.Items);
    }
}
