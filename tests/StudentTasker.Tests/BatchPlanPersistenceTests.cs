using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using StudentTasker.Api.Contracts;
using StudentTasker.Api.Data;
using StudentTasker.Api.Services;
using Xunit;

namespace StudentTasker.Tests;

public sealed class BatchPlanPersistenceTests
{
    private static readonly DateTime BaseTime = new(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);

    // У базі за замовчуванням лише 2 початкові предмети (seed у міграції).
    private const int SeededSubjectCount = 2;

    private static DbContextOptions<StudentTaskerDbContext> CreateOptions(string dbPath) =>
        new DbContextOptionsBuilder<StudentTaskerDbContext>()
            .UseSqlite($"Data Source={dbPath};Pooling=False")
            .Options;

    private static string NewTempDbPath(string prefix) =>
        Path.Combine(Path.GetTempPath(), $"{prefix}_{Guid.NewGuid():N}.db");

    private static void DeleteIfExists(string path)
    {
        if (File.Exists(path)) File.Delete(path);
    }

    [Fact]
    public async Task CreateBatchPlan_ValidDataWithOverload_CommitsAtomicallyWithWarning()
    {
        var tempDb = NewTempDbPath("st_batch_ok");
        try
        {
            await using (var db1 = new StudentTaskerDbContext(CreateOptions(tempDb)))
            {
                // Підготовка
                await db1.Database.MigrateAsync();
                var service = new SubjectBatchPlanService(db1);

                var request = new CreateSubjectBatchPlanRequest(
                    "Веб-програмування",
                    "Сидоренко С.С.",
                    [
                        new("Лаба 1", "HTML/CSS", BaseTime.AddDays(1)),
                        new("Лаба 2", "JS DOM", BaseTime.AddDays(2)),
                        new("Лаба 3", "REST API", BaseTime.AddDays(3)),
                        new("Лаба 4", "React SPA", BaseTime.AddDays(4))
                    ]);

                // Дія
                var result = await service.CreateBatchPlanAsync(request, BaseTime);

                // Перевірка
                Assert.True(result.Success);
                Assert.NotNull(result.Plan);
                Assert.Equal(4, result.Plan.Tasks.Count);
                Assert.Single(result.Plan.Warnings);
            }

            // Перевірка через новий контекст: дані справді збережені в файлі БД
            await using (var db2 = new StudentTaskerDbContext(CreateOptions(tempDb)))
            {
                var subject = await db2.Subjects.Include(s => s.Tasks)
                    .FirstOrDefaultAsync(s => s.Name == "Веб-програмування");
                Assert.NotNull(subject);
                Assert.Equal(4, subject.Tasks.Count);
                Assert.Contains(subject.Tasks, t => t.Description == "HTML/CSS");
            }
        }
        finally
        {
            DeleteIfExists(tempDb);
        }
    }

    [Fact]
    public async Task CreateBatchPlan_WhenSecondInsertFailsByTrigger_RollsBackSubjectAtomically()
    {
        var tempDb = NewTempDbPath("st_batch_rb");
        try
        {
            await using (var db1 = new StudentTaskerDbContext(CreateOptions(tempDb)))
            {
                // Підготовка: тригер імітує збій вставки завдання після успішної вставки предмета
                await db1.Database.MigrateAsync();
                await db1.Database.ExecuteSqlRawAsync("""
                    CREATE TRIGGER test_reject_task
                    BEFORE INSERT ON Tasks
                    BEGIN
                        SELECT RAISE(ABORT, 'controlled failure');
                    END;
                    """);

                var service = new SubjectBatchPlanService(db1);
                var request = new CreateSubjectBatchPlanRequest(
                    "Атомарний предмет",
                    "Коваленко К.К.",
                    [
                        new("Завдання 1", null, BaseTime.AddDays(5)),
                        new("Завдання 2", null, BaseTime.AddDays(10))
                    ]);

                // Дія
                var result = await service.CreateBatchPlanAsync(request, BaseTime);

                // Перевірка
                Assert.False(result.Success);
                Assert.Equal("persistence_error", result.ErrorCode);
            }

            // Перевірка: ні предмет, ні завдання не залишились у БД
            await using (var db2 = new StudentTaskerDbContext(CreateOptions(tempDb)))
            {
                Assert.Null(await db2.Subjects.FirstOrDefaultAsync(s => s.Name == "Атомарний предмет"));
                Assert.Equal(SeededSubjectCount, await db2.Subjects.CountAsync());
                Assert.Empty(await db2.Tasks.ToListAsync());
            }
        }
        finally
        {
            DeleteIfExists(tempDb);
        }
    }

    [Theory]
    [InlineData("Бази даних")]
    [InlineData("бази даних")]
    [InlineData("  БАЗИ ДАНИХ  ")]
    public async Task CreateBatchPlan_DuplicateSubjectName_RejectsIgnoringCaseAndSpaces(string subjectName)
    {
        var tempDb = NewTempDbPath("st_batch_dup");
        try
        {
            await using (var db1 = new StudentTaskerDbContext(CreateOptions(tempDb)))
            {
                // Підготовка: предмет «Бази даних» уже є серед початкових даних
                await db1.Database.MigrateAsync();
                var service = new SubjectBatchPlanService(db1);
                var request = new CreateSubjectBatchPlanRequest(
                    subjectName,
                    "Інший викладач",
                    [
                        new("Завдання 1", null, BaseTime.AddDays(5)),
                        new("Завдання 2", null, BaseTime.AddDays(10))
                    ]);

                // Дія
                var result = await service.CreateBatchPlanAsync(request, BaseTime);

                // Перевірка
                Assert.False(result.Success);
                Assert.Equal("duplicate_subject", result.ErrorCode);
            }

            await using (var db2 = new StudentTaskerDbContext(CreateOptions(tempDb)))
            {
                Assert.Equal(SeededSubjectCount, await db2.Subjects.CountAsync());
                Assert.Empty(await db2.Tasks.ToListAsync());
            }
        }
        finally
        {
            DeleteIfExists(tempDb);
        }
    }

    [Fact]
    public async Task CreateBatchPlan_RuleRejection_SavesNothing()
    {
        var tempDb = NewTempDbPath("st_batch_rule");
        try
        {
            await using (var db1 = new StudentTaskerDbContext(CreateOptions(tempDb)))
            {
                // Підготовка: одне завдання порушує мінімум пакета
                await db1.Database.MigrateAsync();
                var service = new SubjectBatchPlanService(db1);
                var request = new CreateSubjectBatchPlanRequest(
                    "Новий предмет",
                    "Викладач",
                    [new("Єдине завдання", null, BaseTime.AddDays(5))]);

                // Дія
                var result = await service.CreateBatchPlanAsync(request, BaseTime);

                // Перевірка
                Assert.False(result.Success);
                Assert.Equal("too_few_tasks", result.ErrorCode);
            }

            await using (var db2 = new StudentTaskerDbContext(CreateOptions(tempDb)))
            {
                Assert.Null(await db2.Subjects.FirstOrDefaultAsync(s => s.Name == "Новий предмет"));
                Assert.Empty(await db2.Tasks.ToListAsync());
            }
        }
        finally
        {
            DeleteIfExists(tempDb);
        }
    }

    [Fact]
    public async Task CreateBatchPlan_UnspecifiedKindDeadline_IsStoredAsSameUtcMoment()
    {
        var tempDb = NewTempDbPath("st_batch_kind");
        try
        {
            // Підготовка: 2026-12-20 10:00 без Kind (як після JSON без «Z»)
            var unspecified = new DateTime(2026, 12, 20, 10, 0, 0, DateTimeKind.Unspecified);

            await using (var db1 = new StudentTaskerDbContext(CreateOptions(tempDb)))
            {
                await db1.Database.MigrateAsync();
                var service = new SubjectBatchPlanService(db1);
                var request = new CreateSubjectBatchPlanRequest(
                    "Часові пояси",
                    "Викладач",
                    [
                        new("Завдання 1", null, unspecified),
                        new("Завдання 2", null, BaseTime.AddDays(30))
                    ]);

                // Дія
                var result = await service.CreateBatchPlanAsync(request, BaseTime);
                Assert.True(result.Success);
            }

            // Перевірка: збережено 10:00 UTC незалежно від часового поясу машини
            await using (var db2 = new StudentTaskerDbContext(CreateOptions(tempDb)))
            {
                var task = await db2.Tasks.SingleAsync(t => t.Title == "Завдання 1");
                Assert.Equal(unspecified.Ticks, task.Deadline.Ticks);
            }
        }
        finally
        {
            DeleteIfExists(tempDb);
        }
    }

    [Fact]
    public async Task Migrate_AddTaskDescription_KeepsExistingTasksWithNullDescription()
    {
        var tempDb = NewTempDbPath("st_migration");
        try
        {
            await using (var db1 = new StudentTaskerDbContext(CreateOptions(tempDb)))
            {
                // Підготовка: знаходимо міграцію перед AddTaskDescription і мігруємо лише до неї
                var migrations = db1.Database.GetMigrations().ToList();
                var index = migrations.FindIndex(m => m.EndsWith("AddTaskDescription", StringComparison.Ordinal));
                Assert.True(index > 0, "Перед AddTaskDescription має існувати попередня міграція.");

                await db1.GetService<IMigrator>().MigrateAsync(migrations[index - 1]);

                // Старий запис без стовпця Description (предмет з Id = 1 додано початковими даними)
                await db1.Database.ExecuteSqlRawAsync("""
                    INSERT INTO Tasks (Id, SubjectId, Title, Deadline, Status)
                    VALUES (100, 1, 'Старе завдання', '2026-12-20 10:00:00', 'Pending');
                    """);

                // Дія: застосовуємо решту міграцій, зокрема AddTaskDescription
                await db1.Database.MigrateAsync();
            }

            // Перевірка: старий запис збережено, нове поле порожнє
            await using (var db2 = new StudentTaskerDbContext(CreateOptions(tempDb)))
            {
                var task = await db2.Tasks.SingleAsync(t => t.Id == 100);
                Assert.Equal("Старе завдання", task.Title);
                Assert.Equal(1, task.SubjectId);
                Assert.Null(task.Description);
            }
        }
        finally
        {
            DeleteIfExists(tempDb);
        }
    }
}
