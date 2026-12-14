using StudentTasker.Api.Contracts;
using StudentTasker.Api.Rules;
using Xunit;

namespace StudentTasker.Tests;

public sealed class StudyWorkloadRuleTests
{
    private static readonly DateTime FixedNow = new(2026, 12, 10, 10, 0, 0, DateTimeKind.Utc);

    private static BatchTaskItemInput Item(string title, DateTime deadline) =>
        new(title, null, deadline);

    private static List<BatchTaskItemInput> TasksEvery(int count, int stepDays) =>
        Enumerable.Range(1, count)
            .Select(i => Item($"Завдання {i}", FixedNow.AddDays(i * stepDays)))
            .ToList();

    // ---------- Звичайний випадок ----------

    [Fact]
    public void Evaluate_NormalSpacing_AllowsWithoutWarnings()
    {
        // Підготовка
        var tasks = new List<BatchTaskItemInput>
        {
            new("Лабораторна №1", "Базові класи", FixedNow.AddDays(7)),
            new("Лабораторна №2", "Репозиторії", FixedNow.AddDays(21)),
            new("Контрольна робота", null, FixedNow.AddDays(35))
        };

        // Дія
        var result = StudyWorkloadRule.Evaluate("Архітектура ПЗ", "Іваненко І.І.", tasks, FixedNow);

        // Перевірка
        Assert.True(result.IsAllowed);
        Assert.Null(result.ErrorCode);
        Assert.Null(result.ErrorMessage);
        Assert.Empty(result.Warnings);
    }

    // ---------- Попередження про перевантаження (7 днів, понад 3 дедлайни) ----------

    [Theory]
    [InlineData(3, 0)]
    [InlineData(4, 1)]
    public void Evaluate_WeeklyDensity_ReturnsExpectedWarningCount(int taskCount, int expectedWarnings)
    {
        // Підготовка: завдання щодня, першого, другого, ... дня
        var tasks = TasksEvery(taskCount, stepDays: 1);

        // Дія
        var result = StudyWorkloadRule.Evaluate("Комп'ютерні мережі", "Петренко П.П.", tasks, FixedNow);

        // Перевірка: попередження не блокує операцію
        Assert.True(result.IsAllowed);
        Assert.Equal(expectedWarnings, result.Warnings.Count);
    }

    [Fact]
    public void Evaluate_FourthDeadlineExactlySevenDaysAfterFirst_ReturnsWarning()
    {
        // Підготовка: дні 1, 2, 3 та 8 — останній рівно через 7 днів після першого (межа вікна включена)
        var tasks = new List<BatchTaskItemInput>
        {
            Item("A", FixedNow.AddDays(1)),
            Item("B", FixedNow.AddDays(2)),
            Item("C", FixedNow.AddDays(3)),
            Item("D", FixedNow.AddDays(8))
        };

        // Дія
        var result = StudyWorkloadRule.Evaluate("Предмет", "Викладач", tasks, FixedNow);

        // Перевірка
        Assert.True(result.IsAllowed);
        Assert.Single(result.Warnings);
    }

    [Fact]
    public void Evaluate_FourthDeadlineJustOutsideSevenDayWindow_NoWarning()
    {
        // Підготовка: четвертий дедлайн на 1 хвилину пізніше за 7 днів від першого
        var tasks = new List<BatchTaskItemInput>
        {
            Item("A", FixedNow.AddDays(1)),
            Item("B", FixedNow.AddDays(2)),
            Item("C", FixedNow.AddDays(3)),
            Item("D", FixedNow.AddDays(8).AddMinutes(1))
        };

        // Дія
        var result = StudyWorkloadRule.Evaluate("Предмет", "Викладач", tasks, FixedNow);

        // Перевірка
        Assert.True(result.IsAllowed);
        Assert.Empty(result.Warnings);
    }

    // ---------- Кількість завдань: межі 2 і 10 ----------

    [Theory]
    [InlineData(2)]
    [InlineData(10)]
    public void Evaluate_TaskCountOnAllowedBoundary_Allows(int taskCount)
    {
        // Підготовка: крок 10 днів — без перевантаження, проміжок ≤ 100 днів
        var tasks = TasksEvery(taskCount, stepDays: 10);

        // Дія
        var result = StudyWorkloadRule.Evaluate("Предмет", "Викладач", tasks, FixedNow);

        // Перевірка
        Assert.True(result.IsAllowed);
        Assert.Null(result.ErrorCode);
    }

    [Fact]
    public void Evaluate_SingleTask_RejectsWithTooFewTasks()
    {
        // Підготовка
        var tasks = new List<BatchTaskItemInput> { Item("Єдина робота", FixedNow.AddDays(5)) };

        // Дія
        var result = StudyWorkloadRule.Evaluate("Предмет", "Викладач", tasks, FixedNow);

        // Перевірка
        Assert.False(result.IsAllowed);
        Assert.Equal("too_few_tasks", result.ErrorCode);
    }

    [Fact]
    public void Evaluate_NullOrEmptyTaskList_RejectsWithTooFewTasks()
    {
        // Дія
        var nullResult = StudyWorkloadRule.Evaluate("Предмет", "Викладач", null, FixedNow);
        var emptyResult = StudyWorkloadRule.Evaluate("Предмет", "Викладач", new List<BatchTaskItemInput>(), FixedNow);

        // Перевірка
        Assert.False(nullResult.IsAllowed);
        Assert.Equal("too_few_tasks", nullResult.ErrorCode);
        Assert.False(emptyResult.IsAllowed);
        Assert.Equal("too_few_tasks", emptyResult.ErrorCode);
    }

    [Fact]
    public void Evaluate_ElevenTasks_RejectsWithTooManyTasks()
    {
        // Підготовка
        var tasks = TasksEvery(11, stepDays: 5);

        // Дія
        var result = StudyWorkloadRule.Evaluate("Предмет", "Викладач", tasks, FixedNow);

        // Перевірка
        Assert.False(result.IsAllowed);
        Assert.Equal("too_many_tasks", result.ErrorCode);
    }

    // ---------- Період між першим і останнім дедлайном: межа 120 днів ----------

    [Theory]
    [InlineData(120, true)]
    [InlineData(121, false)]
    public void Evaluate_SpanBoundary_ReturnsExpectedResult(int spanDays, bool expectAllowed)
    {
        // Підготовка: два завдання, між дедлайнами рівно spanDays днів
        var tasks = new List<BatchTaskItemInput>
        {
            Item("Перше", FixedNow.AddDays(1)),
            Item("Останнє", FixedNow.AddDays(1 + spanDays))
        };

        // Дія
        var result = StudyWorkloadRule.Evaluate("Предмет", "Викладач", tasks, FixedNow);

        // Перевірка
        Assert.Equal(expectAllowed, result.IsAllowed);
        Assert.Equal(expectAllowed ? null : "span_too_large", result.ErrorCode);
    }

    // ---------- Дедлайни ----------

    [Fact]
    public void Evaluate_DeadlineInThePast_RejectsWithInvalidDeadline()
    {
        // Підготовка
        var tasks = new List<BatchTaskItemInput>
        {
            Item("Робота 1", FixedNow.AddDays(-1)),
            Item("Робота 2", FixedNow.AddDays(5))
        };

        // Дія
        var result = StudyWorkloadRule.Evaluate("Предмет", "Викладач", tasks, FixedNow);

        // Перевірка: у повідомленні названо проблемне завдання
        Assert.False(result.IsAllowed);
        Assert.Equal("invalid_deadline", result.ErrorCode);
        Assert.Contains("Робота 1", result.ErrorMessage);
    }

    [Fact]
    public void Evaluate_DeadlineEqualToCurrentTime_RejectsWithInvalidDeadline()
    {
        // Підготовка: дедлайн рівно «зараз» уже не є майбутнім
        var tasks = new List<BatchTaskItemInput>
        {
            Item("Робота 1", FixedNow),
            Item("Робота 2", FixedNow.AddDays(5))
        };

        // Дія
        var result = StudyWorkloadRule.Evaluate("Предмет", "Викладач", tasks, FixedNow);

        // Перевірка
        Assert.False(result.IsAllowed);
        Assert.Equal("invalid_deadline", result.ErrorCode);
    }

    [Fact]
    public void Evaluate_DeadlineOneSecondInFuture_Allows()
    {
        // Підготовка: сусіднє значення біля межі — на секунду пізніше «зараз»
        var tasks = new List<BatchTaskItemInput>
        {
            Item("Робота 1", FixedNow.AddSeconds(1)),
            Item("Робота 2", FixedNow.AddDays(5))
        };

        // Дія
        var result = StudyWorkloadRule.Evaluate("Предмет", "Викладач", tasks, FixedNow);

        // Перевірка
        Assert.True(result.IsAllowed);
    }

    [Fact]
    public void Evaluate_DefaultDeadline_RejectsWithInvalidDeadline()
    {
        // Підготовка: у JSON дедлайн не передано, тому значення дорівнює default
        var tasks = new List<BatchTaskItemInput>
        {
            Item("Без дати", default),
            Item("З датою", FixedNow.AddDays(5))
        };

        // Дія
        var result = StudyWorkloadRule.Evaluate("Предмет", "Викладач", tasks, FixedNow);

        // Перевірка
        Assert.False(result.IsAllowed);
        Assert.Equal("invalid_deadline", result.ErrorCode);
    }

    [Fact]
    public void Evaluate_UnspecifiedKindDeadline_IsTreatedAsUtc()
    {
        // Підготовка: дата без «Z» після десеріалізації має Kind = Unspecified
        var unspecified = DateTime.SpecifyKind(FixedNow.AddDays(5), DateTimeKind.Unspecified);
        var tasks = new List<BatchTaskItemInput>
        {
            Item("Робота 1", unspecified),
            Item("Робота 2", FixedNow.AddDays(10))
        };

        // Дія
        var result = StudyWorkloadRule.Evaluate("Предмет", "Викладач", tasks, FixedNow);

        // Перевірка: результат не залежить від часового поясу машини
        Assert.True(result.IsAllowed);
    }

    // ---------- Порожні обов'язкові поля ----------

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Evaluate_BlankSubjectName_RejectsWithEmptySubjectName(string? subjectName)
    {
        // Підготовка
        var tasks = TasksEvery(2, stepDays: 10);

        // Дія
        var result = StudyWorkloadRule.Evaluate(subjectName, "Викладач", tasks, FixedNow);

        // Перевірка
        Assert.False(result.IsAllowed);
        Assert.Equal("empty_subject_name", result.ErrorCode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Evaluate_BlankTeacherName_RejectsWithEmptyTeacherName(string? teacherName)
    {
        // Підготовка
        var tasks = TasksEvery(2, stepDays: 10);

        // Дія
        var result = StudyWorkloadRule.Evaluate("Предмет", teacherName, tasks, FixedNow);

        // Перевірка
        Assert.False(result.IsAllowed);
        Assert.Equal("empty_teacher_name", result.ErrorCode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Evaluate_BlankTaskTitle_RejectsWithEmptyTaskTitle(string? title)
    {
        // Підготовка
        var tasks = new List<BatchTaskItemInput>
        {
            new(title, null, FixedNow.AddDays(5)),
            Item("Робота 2", FixedNow.AddDays(10))
        };

        // Дія
        var result = StudyWorkloadRule.Evaluate("Предмет", "Викладач", tasks, FixedNow);

        // Перевірка
        Assert.False(result.IsAllowed);
        Assert.Equal("empty_task_title", result.ErrorCode);
    }

    // ---------- Відмова не повертає попереджень ----------

    [Fact]
    public void Evaluate_Rejection_ReturnsNoWarnings()
    {
        // Підготовка
        var tasks = new List<BatchTaskItemInput> { Item("Єдина робота", FixedNow.AddDays(5)) };

        // Дія
        var result = StudyWorkloadRule.Evaluate("Предмет", "Викладач", tasks, FixedNow);

        // Перевірка
        Assert.False(result.IsAllowed);
        Assert.Empty(result.Warnings);
    }
}
