using StudentTasker.Api.Contracts;
using StudentTasker.Api.Models;
using TaskStatus = StudentTasker.Api.Models.TaskStatus;

namespace StudentTasker.Api.Services;

public sealed class TaskStatusService(InMemoryStore store)
{
    // UC-03 (Основний сценарій та A1): Перемкнути статус завдання (Pending/Overdue <-> Completed)
    public TaskStatusResult ToggleTaskStatus(int taskId)
    {
        lock (store.SyncRoot)
        {
            var task = store.Tasks.FirstOrDefault(t => t.Id == taskId);
            if (task is null)
                return new(false, "task_not_found", "Завдання з вказаним ID не знайдено.", null);

            task.Status = task.Status == TaskStatus.Completed
                ? TaskStatus.Pending
                : TaskStatus.Completed;

            var subjectName = store.Subjects.FirstOrDefault(s => s.Id == task.SubjectId)?.Name ?? "Невідомий предмет";
            var dto = new TaskDto(task.Id, task.SubjectId, subjectName, task.Title, task.Deadline, task.Status);

            return new(true, null, null, dto);
        }
    }

    public TaskStatusResult SetTaskStatus(int taskId, TaskStatus newStatus)
    {
        if (!Enum.IsDefined(newStatus))
            return new(false, "invalid_status", "Вказано некоректний статус завдання.", null);

        lock (store.SyncRoot)
        {
            var task = store.Tasks.FirstOrDefault(t => t.Id == taskId);
            if (task is null)
                return new(false, "task_not_found", "Завдання з вказаним ID не знайдено.", null);

            task.Status = newStatus;

            var subjectName = store.Subjects.FirstOrDefault(s => s.Id == task.SubjectId)?.Name ?? "Невідомий предмет";
            var dto = new TaskDto(task.Id, task.SubjectId, subjectName, task.Title, task.Deadline, task.Status);

            return new(true, null, null, dto);
        }
    }
}