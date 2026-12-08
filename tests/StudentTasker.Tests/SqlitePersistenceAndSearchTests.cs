using Microsoft.EntityFrameworkCore;
using StudentTasker.Api.Contracts;
using StudentTasker.Api.Data;
using StudentTasker.Api.Repositories;
using StudentTasker.Api.Services;
using TaskStatus = StudentTasker.Api.Models.TaskStatus;

namespace StudentTasker.Tests;

public sealed class SqlitePersistenceAndSearchTests
{
    private static DbContextOptions<StudentTaskerDbContext> CreateOptions(string dbPath) =>
        new DbContextOptionsBuilder<StudentTaskerDbContext>()
            .UseSqlite($"Data Source={dbPath};Pooling=False")
            .Options;

    [Fact]
    public void SqliteRepository_PersistsTasksAcrossDbContextInstances()
    {
        var tempDb = Path.Combine(Path.GetTempPath(), $"st_test_{Guid.NewGuid():N}.db");
        try
        {
            var future = DateTime.UtcNow.AddDays(5);

            // Сеанс 1: створення запису в БД
            using (var db1 = new StudentTaskerDbContext(CreateOptions(tempDb)))
            {
                db1.Database.Migrate();
                var service1 = new TaskManagementService(new SqliteTaskRepository(db1), new SqliteSubjectRepository(db1));
                var created = service1.CreateTask(new CreateTaskRequest("Завдання у SQLite", 1, future));
                Assert.True(created.Success);
            }

            // Сеанс 2 (імітація перезапуску сервера з новим контекстом)
            using (var db2 = new StudentTaskerDbContext(CreateOptions(tempDb)))
            {
                var service2 = new TaskManagementService(new SqliteTaskRepository(db2), new SqliteSubjectRepository(db2));
                var tasks = service2.GetTasks();
                Assert.Single(tasks);
                Assert.Equal("Завдання у SQLite", tasks[0].Title);
            }
        }
        finally
        {
            if (File.Exists(tempDb)) File.Delete(tempDb);
        }
    }

    [Fact]
    public void SearchTasks_FindsByKeywordAndDetectsOverdue()
    {
        var tempDb = Path.Combine(Path.GetTempPath(), $"st_search_{Guid.NewGuid():N}.db");
        try
        {
            var baseTime = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
            using (var db = new StudentTaskerDbContext(CreateOptions(tempDb)))
            {
                db.Database.Migrate();

                var taskRepo = new SqliteTaskRepository(db);
                var subjectRepo = new SqliteSubjectRepository(db);
                var mgmt = new TaskManagementService(taskRepo, subjectRepo);
                var search = new TaskSearchService(taskRepo, subjectRepo);

                mgmt.CreateTask(new CreateTaskRequest("Лабораторна №5 з ТРПЗ", 1, baseTime.AddDays(2)), baseTime);
                mgmt.CreateTask(new CreateTaskRequest("Курсова робота", 2, baseTime.AddDays(10)), baseTime);

                // Перевірка пошуку за словом у майбутньому моменті часу (коли перше завдання вже прострочене)
                var checkTime = baseTime.AddDays(4);
                var keywordRes = search.SearchTasks("лабораторна", false, checkTime);
                Assert.True(keywordRes.Success);
                Assert.Single(keywordRes.Items);
                Assert.Equal(TaskStatus.Overdue, keywordRes.Items[0].Status);

                // Перевірка відмови при порожньому запиті
                var emptyRes = search.SearchTasks("   ", false, checkTime);
                Assert.False(emptyRes.Success);
                Assert.Equal("empty_query", emptyRes.ErrorCode);
            }
        }
        finally
        {
            if (File.Exists(tempDb)) File.Delete(tempDb);
        }
    }
}