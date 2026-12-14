using System.Text;
using StudentTasker.Api.Contracts;
using StudentTasker.Api.Rules;
using Xunit;
using TaskStatus = StudentTasker.Api.Models.TaskStatus;

namespace StudentTasker.Tests;

public sealed class IcsCalendarFormatterTests
{
    private static readonly DateTime FixedNow = new(2026, 12, 10, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void FormatTasks_ExportsOnlyNonCompletedTasks()
    {
        // Підготовка
        var tasks = new List<TaskDto>
        {
            new(1, 1, "ТРПЗ", "Лабораторна №6", FixedNow.AddDays(3), TaskStatus.Pending),
            new(2, 1, "ТРПЗ", "Лабораторна №5", FixedNow.AddDays(-2), TaskStatus.Completed)
        };

        // Дія
        var ics = IcsCalendarFormatter.FormatTasks(tasks, FixedNow);

        // Перевірка
        Assert.Contains("BEGIN:VCALENDAR", ics);
        Assert.Contains("SUMMARY:[ТРПЗ] Лабораторна №6", ics);
        Assert.DoesNotContain("Лабораторна №5", ics);
    }

    [Fact]
    public void FormatTasks_EmptyList_ReturnsCalendarWithoutEvents()
    {
        // Дія
        var ics = IcsCalendarFormatter.FormatTasks(new List<TaskDto>(), FixedNow);

        // Перевірка
        Assert.Contains("BEGIN:VCALENDAR", ics);
        Assert.Contains("END:VCALENDAR", ics);
        Assert.DoesNotContain("BEGIN:VEVENT", ics);
    }

    [Fact]
    public void FormatTasks_PendingTask_WritesExpectedUtcDatesAndUid()
    {
        // Підготовка: дедлайн 2026-12-13 10:00 UTC, час генерації 2026-12-10 10:00 UTC
        var tasks = new List<TaskDto>
        {
            new(7, 1, "ТРПЗ", "Лабораторна №6", FixedNow.AddDays(3), TaskStatus.Pending)
        };

        // Дія
        var ics = IcsCalendarFormatter.FormatTasks(tasks, FixedNow);

        // Перевірка
        Assert.Contains("UID:studenttasker-task-7@tr43.local", ics);
        Assert.Contains("DTSTAMP:20261210T100000Z", ics);
        Assert.Contains("DTSTART:20261213T100000Z", ics);
        Assert.Contains("STATUS:CONFIRMED", ics);
        Assert.DoesNotContain("CATEGORIES:OVERDUE", ics);
    }

    [Fact]
    public void FormatTasks_OverdueTask_UsesValidEventStatusAndOverdueCategory()
    {
        // Підготовка
        var tasks = new List<TaskDto>
        {
            new(3, 1, "ТРПЗ", "Прострочена робота", FixedNow.AddDays(-1), TaskStatus.Overdue)
        };

        // Дія
        var ics = IcsCalendarFormatter.FormatTasks(tasks, FixedNow);

        // Перевірка: NEEDS-ACTION недопустимий для VEVENT
        Assert.DoesNotContain("NEEDS-ACTION", ics);
        Assert.Contains("STATUS:CONFIRMED", ics);
        Assert.Contains("CATEGORIES:OVERDUE", ics);
    }

    [Fact]
    public void FormatTasks_SpecialCharactersInTitle_AreEscaped()
    {
        // Підготовка
        var tasks = new List<TaskDto>
        {
            new(1, 1, "ТРПЗ", "Звіт, частина 1; фінал", FixedNow.AddDays(3), TaskStatus.Pending)
        };

        // Дія
        var ics = IcsCalendarFormatter.FormatTasks(tasks, FixedNow);

        // Перевірка
        Assert.Contains("SUMMARY:[ТРПЗ] Звіт\\, частина 1\\; фінал", ics);
    }

    [Fact]
    public void FormatTasks_UsesCrlfLineEndings()
    {
        // Підготовка
        var tasks = new List<TaskDto>
        {
            new(1, 1, "ТРПЗ", "Робота", FixedNow.AddDays(3), TaskStatus.Pending)
        };

        // Дія
        var ics = IcsCalendarFormatter.FormatTasks(tasks, FixedNow);

        // Перевірка: жодного «голого» LF без попереднього CR
        Assert.DoesNotContain("\n", ics.Replace("\r\n", string.Empty));
    }

    [Fact]
    public void FormatTasks_LongTitle_IsFoldedToSeventyFiveOctets()
    {
        // Підготовка: кирилична назва, що значно перевищує 75 октетів
        var longTitle = new string('а', 100);
        var tasks = new List<TaskDto>
        {
            new(1, 1, "ТРПЗ", longTitle, FixedNow.AddDays(3), TaskStatus.Pending)
        };

        // Дія
        var ics = IcsCalendarFormatter.FormatTasks(tasks, FixedNow);

        // Перевірка: жоден фізичний рядок не довший за 75 байтів UTF-8,
        // а після розгортання складених рядків назва повна
        var lines = ics.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        Assert.All(lines, line => Assert.True(Encoding.UTF8.GetByteCount(line) <= 75));

        var unfolded = ics.Replace("\r\n ", string.Empty);
        Assert.Contains($"SUMMARY:[ТРПЗ] {longTitle}", unfolded);
    }
}
