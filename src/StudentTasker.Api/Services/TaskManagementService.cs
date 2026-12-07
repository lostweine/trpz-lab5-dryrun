using StudentTasker.Api.Contracts;
using StudentTasker.Api.Models;
using TaskStatus = StudentTasker.Api.Models.TaskStatus;

namespace StudentTasker.Api.Services;

public sealed class TaskManagementService(InMemoryStore store)
{
    public IReadOnlyList<Subject> GetSubjects()
    {
        lock (store.SyncRoot)
        {
            return store.Subjects.ToList();
        }
    }

    public IReadOnlyList<TaskDto> GetTasks()
    {
        lock (store.SyncRoot)
        {
            return store.Tasks
                .Select(t =>
                {
                    var subjectName = store.Subjects.FirstOrDefault(s => s.Id == t.SubjectId)?.Name ?? "Невідомий предмет";
                    return ToDto(t, subjectName);
                })
                .ToList();
        }
    }

    public TaskOperationResult CreateTask(CreateTaskRequest request, DateTime? currentTimeUtc = null)
    {
        var now = currentTimeUtc ?? DateTime.UtcNow;

        if (string.IsNullOrWhiteSpace(request.Title))
            return new(false, "empty_title", "Назва завдання не може бути порожньою.", null);

        if (request.Deadline == default || request.Deadline.ToUniversalTime() <= now)
            return new(false, "invalid_deadline", "Дата дедлайну має бути коректною та в майбутньому.", null);

        lock (store.SyncRoot)
        {
            var subject = store.Subjects.FirstOrDefault(s => s.Id == request.SubjectId);
            if (subject is null)
                return new(false, "subject_not_found", "Обраний навчальний предмет не існує.", null);

            var task = new TaskItem
            {
                Id = store.NextTaskId(),
                SubjectId = subject.Id,
                Title = request.Title.Trim(),
                Deadline = request.Deadline.ToUniversalTime(),
                Status = TaskStatus.Pending
            };

            store.Tasks.Add(task);
            return new(true, null, null, ToDto(task, subject.Name));
        }
    }

    public TaskOperationResult UpdateTask(int taskId, UpdateTaskRequest request, DateTime? currentTimeUtc = null)
    {
        var now = currentTimeUtc ?? DateTime.UtcNow;

        if (string.IsNullOrWhiteSpace(request.Title))
            return new(false, "empty_title", "Назва завдання не може бути порожньою.", null);

        if (request.Deadline == default || request.Deadline.ToUniversalTime() <= now)
            return new(false, "invalid_deadline", "Дата дедлайну має бути коректною та в майбутньому.", null);

        lock (store.SyncRoot)
        {
            var task = store.Tasks.FirstOrDefault(t => t.Id == taskId);
            if (task is null)
                return new(false, "task_not_found", "Завдання з вказаним ID не знайдено.", null);

            var subject = store.Subjects.FirstOrDefault(s => s.Id == request.SubjectId);
            if (subject is null)
                return new(false, "subject_not_found", "Обраний навчальний предмет не існує.", null);

            task.Title = request.Title.Trim();
            task.SubjectId = subject.Id;
            task.Deadline = request.Deadline.ToUniversalTime();

            return new(true, null, null, ToDto(task, subject.Name));
        }
    }

    public TaskOperationResult DeleteTask(int taskId)
    {
        lock (store.SyncRoot)
        {
            var task = store.Tasks.FirstOrDefault(t => t.Id == taskId);
            if (task is null)
                return new(false, "task_not_found", "Завдання з вказаним ID не знайдено.", null);

            var subjectName = store.Subjects.FirstOrDefault(s => s.Id == task.SubjectId)?.Name ?? "Невідомий предмет";
            store.Tasks.Remove(task);

            return new(true, null, null, ToDto(task, subjectName));
        }
    }

    private static TaskDto ToDto(TaskItem task, string subjectName) =>
        new(task.Id, task.SubjectId, subjectName, task.Title, task.Deadline, task.Status);
}