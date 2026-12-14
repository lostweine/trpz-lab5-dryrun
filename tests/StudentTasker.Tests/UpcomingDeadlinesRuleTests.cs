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
        var tasks = new List<TaskDto>
        {
            Item(1, FixedNow.AddDays(5)),
            Item(2, FixedNow.AddDays(2)),
            Item(3, FixedNow.AddDays(10)),
            Item(4, FixedNow.AddDays(1), TaskStatus.Completed)
        };
        var result = UpcomingDeadlinesRule.Select(tasks, 7, FixedNow);
        Assert.True(result.IsAllowed);
        Assert.Equal(new[] { 2, 1 }, Ids(result));
    }

    [Fact]
    public void Select_DeadlineExactlyAtWindowEnd_IsIncluded()
    {
        var tasks = new List<TaskDto> { Item(1, FixedNow.AddDays(7)) };
        var result = UpcomingDeadlinesRule.Select(tasks, 7, FixedNow);
        Assert.Equal(new[] { 1 }, Ids(result));
    }

    [Fact]
    public void Select_DeadlineOneMinuteAfterWindowEnd_IsExcluded()
    {
        var tasks = new List<TaskDto> { Item(1, FixedNow.AddDays(7).AddMinutes(1)) };
        var result = UpcomingDeadlinesRule.Select(tasks, 7, FixedNow);
        Assert.True(result.IsAllowed);
        Assert.Empty(result.Items);
    }

    [Fact]
    public void Select_DeadlineEqualToNow_IsExcluded()
    {
        var tasks = new List<TaskDto> { Item(1, FixedNow) };
        var result = UpcomingDeadlinesRule.Select(tasks, 7, FixedNow);
        Assert.Empty(result.Items);
    }

    [Fact]
    public void Select_DeadlineOneSecondInFuture_IsIncluded()
    {
        var tasks = new List<TaskDto> { Item(1, FixedNow.AddSeconds(1)) };
        var result = UpcomingDeadlinesRule.Select(tasks, 7, FixedNow);
        Assert.Equal(new[] { 1 }, Ids(result));
    }

    [Fact]
    public void Select_OverdueAndCompletedTasks_AreExcluded()
    {
        var tasks = new List<TaskDto>
        {
            Item(1, FixedNow.AddDays(-1), TaskStatus.Overdue),
            Item(2, FixedNow.AddDays(2), TaskStatus.Completed),
            Item(3, FixedNow.AddDays(3))
        };
        var result = UpcomingDeadlinesRule.Select(tasks, 7, FixedNow);
        Assert.Equal(new[] { 3 }, Ids(result));
    }

    [Fact]
    public void Select_UnspecifiedKindDeadline_IsTreatedAsUtc()
    {
        var unspecified = DateTime.SpecifyKind(FixedNow.AddDays(2), DateTimeKind.Unspecified);
        var tasks = new List<TaskDto> { Item(1, unspecified) };
        var result = UpcomingDeadlinesRule.Select(tasks, 7, FixedNow);
        Assert.Equal(new[] { 1 }, Ids(result));
    }

    [Fact]
    public void Select_EmptyList_ReturnsEmptySuccess()
    {
        var result = UpcomingDeadlinesRule.Select([], 7, FixedNow);
        Assert.True(result.IsAllowed);
        Assert.Empty(result.Items);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(30)]
    public void Select_DaysOnAllowedBoundary_IsAllowed(int days)
    {
        var result = UpcomingDeadlinesRule.Select([], days, FixedNow);
        Assert.True(result.IsAllowed);
        Assert.Null(result.ErrorCode);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(31)]
    public void Select_DaysOutsideRange_RejectsWithInvalidDays(int days)
    {
        var tasks = new List<TaskDto> { Item(1, FixedNow.AddDays(2)) };
        var result = UpcomingDeadlinesRule.Select(tasks, days, FixedNow);
        Assert.False(result.IsAllowed);
        Assert.Equal("invalid_days", result.ErrorCode);
        Assert.Empty(result.Items);
    }
}
