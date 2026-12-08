using StudentTasker.Api.Contracts;
using StudentTasker.Api.Models;
using StudentTasker.Api.Repositories;
using StudentTasker.Api.Services;
using TaskStatus = StudentTasker.Api.Models.TaskStatus;

namespace StudentTasker.Tests;

public sealed class TaskManagementTests
{
    private static readonly DateTime FixedNow = new(2026, 11, 29, 10, 0, 0, DateTimeKind.Utc);

    private static (InMemoryStore Store, TaskManagementService Service) CreateService()
    {
        var store = new InMemoryStore();
        var service = new TaskManagementService(
            new InMemoryTaskRepository(store),
            new InMemorySubjectRepository(store));
        return (store, service);
    }

    [Fact]
    public void CreateTask_ValidInput_StoresTaskWithPendingStatus()
    {
        var (store, service) = CreateService();
        var deadline = FixedNow.AddDays(3);

        var result = service.CreateTask(new CreateTaskRequest("Лабораторна робота №4", 1, deadline), FixedNow);

        Assert.True(result.Success);
        Assert.NotNull(result.Task);
        Assert.Equal("Лабораторна робота №4", result.Task.Title);
        Assert.Equal(TaskStatus.Pending, result.Task.Status);
        Assert.Single(store.Tasks);
    }

    [Theory]
    [InlineData("", 1, 5, "empty_title")]
    [InlineData("   ", 1, 5, "empty_title")]
    [InlineData("Прострочене завдання", 1, -1, "invalid_deadline")]
    [InlineData("Неіснуючий предмет", 999, 5, "subject_not_found")]
    public void CreateTask_InvalidInput_RejectsAndLeavesStoreUnchanged(
        string title, int subjectId, int daysOffset, string expectedCode)
    {
        var (store, service) = CreateService();
        var deadline = FixedNow.AddDays(daysOffset);

        var result = service.CreateTask(new CreateTaskRequest(title, subjectId, deadline), FixedNow);

        Assert.False(result.Success);
        Assert.Equal(expectedCode, result.ErrorCode);
        Assert.Empty(store.Tasks);
    }

    [Fact]
    public void UpdateTask_ValidInput_UpdatesExistingTask()
    {
        var (store, service) = CreateService();
        var created = service.CreateTask(new CreateTaskRequest("Стара назва", 1, FixedNow.AddDays(2)), FixedNow).Task!;

        var newDeadline = FixedNow.AddDays(7);
        var updateResult = service.UpdateTask(created.Id, new UpdateTaskRequest("Оновлена назва", 2, newDeadline), FixedNow);

        Assert.True(updateResult.Success);
        Assert.NotNull(updateResult.Task);
        Assert.Equal("Оновлена назва", updateResult.Task.Title);
        Assert.Equal(2, updateResult.Task.SubjectId);
        Assert.Equal(newDeadline, updateResult.Task.Deadline);
        Assert.Single(store.Tasks);
    }

    [Fact]
    public void UpdateTask_InvalidInput_RejectsAndPreservesOriginalData()
    {
        var (store, service) = CreateService();
        var originalDeadline = FixedNow.AddDays(4);
        var created = service.CreateTask(new CreateTaskRequest("Оригінальна назва", 1, originalDeadline), FixedNow).Task!;

        var updateResult = service.UpdateTask(created.Id, new UpdateTaskRequest("", 1, FixedNow.AddDays(10)), FixedNow);

        Assert.False(updateResult.Success);
        Assert.Equal("empty_title", updateResult.ErrorCode);
        Assert.Equal("Оригінальна назва", store.Tasks[0].Title);
        Assert.Equal(originalDeadline, store.Tasks[0].Deadline);
    }

    [Fact]
    public void DeleteTask_ExistingId_RemovesTaskFromStore()
    {
        var (store, service) = CreateService();
        var created = service.CreateTask(new CreateTaskRequest("Завдання на видалення", 1, FixedNow.AddDays(2)), FixedNow).Task!;

        var deleteResult = service.DeleteTask(created.Id);

        Assert.True(deleteResult.Success);
        Assert.Empty(store.Tasks);
    }

    [Fact]
    public void DeleteTask_NonExistentId_ReturnsNotFoundAndLeavesStoreUnchanged()
    {
        var (store, service) = CreateService();
        service.CreateTask(new CreateTaskRequest("Активне завдання", 1, FixedNow.AddDays(2)), FixedNow);

        var deleteResult = service.DeleteTask(999);

        Assert.False(deleteResult.Success);
        Assert.Equal("task_not_found", deleteResult.ErrorCode);
        Assert.Single(store.Tasks);
    }
}