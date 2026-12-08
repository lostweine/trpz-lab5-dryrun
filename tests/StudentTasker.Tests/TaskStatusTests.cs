using StudentTasker.Api.Models;
using StudentTasker.Api.Repositories;
using StudentTasker.Api.Services;
using TaskStatus = StudentTasker.Api.Models.TaskStatus;

namespace StudentTasker.Tests;

public sealed class TaskStatusTests
{
    [Fact]
    public void ToggleTaskStatus_PendingTask_ChangesToCompleted()
    {
        var store = new InMemoryStore();
        store.Tasks.Add(new TaskItem
        {
            Id = store.NextTaskId(),
            SubjectId = 1,
            Title = "Підготувати звіт",
            Deadline = DateTime.UtcNow.AddDays(2),
            Status = TaskStatus.Pending
        });
        var service = new TaskStatusService(
            new InMemoryTaskRepository(store),
            new InMemorySubjectRepository(store));

        var result = service.ToggleTaskStatus(1);

        Assert.True(result.Success);
        Assert.NotNull(result.Task);
        Assert.Equal(TaskStatus.Completed, result.Task.Status);
        Assert.Equal(TaskStatus.Completed, store.Tasks[0].Status);
    }

    [Fact]
    public void ToggleTaskStatus_NonExistentId_ReturnsErrorAndPreservesStore_ScenarioA2()
    {
        var store = new InMemoryStore();
        store.Tasks.Add(new TaskItem
        {
            Id = store.NextTaskId(),
            SubjectId = 1,
            Title = "Активне завдання",
            Deadline = DateTime.UtcNow.AddDays(2),
            Status = TaskStatus.Pending
        });
        var service = new TaskStatusService(
            new InMemoryTaskRepository(store),
            new InMemorySubjectRepository(store));

        var result = service.ToggleTaskStatus(999);

        Assert.False(result.Success);
        Assert.Equal("task_not_found", result.ErrorCode);
        Assert.Equal(TaskStatus.Pending, store.Tasks[0].Status);
    }
}