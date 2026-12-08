using StudentTasker.Api.Contracts;
using StudentTasker.Api.Models;
using StudentTasker.Api.Repositories;
using TaskStatus = StudentTasker.Api.Models.TaskStatus;

namespace StudentTasker.Api.Services;

public sealed class TaskManagementService(ITaskRepository taskRepo, ISubjectRepository subjectRepo)
{
    public IReadOnlyList<Subject> GetSubjects() => subjectRepo.GetAll();

    public IReadOnlyList<TaskDto> GetTasks(DateTime? currentTimeUtc = null)
    {
        var now = currentTimeUtc ?? DateTime.UtcNow;
        var subjects = subjectRepo.GetAll().ToDictionary(s => s.Id, s => s.Name);

        return taskRepo.GetAll()
            .OrderBy(t => t.Deadline)
            .Select(t =>
            {
                var effectiveStatus = t.Status == TaskStatus.Pending && t.Deadline < now
                    ? TaskStatus.Overdue
                    : t.Status;
                var subjectName = subjects.GetValueOrDefault(t.SubjectId, "Невідомий предмет");
                return new TaskDto(t.Id, t.SubjectId, subjectName, t.Title, t.Deadline, effectiveStatus);
            })
            .ToList();
    }

    public TaskOperationResult CreateTask(CreateTaskRequest request, DateTime? currentTimeUtc = null)
    {
        var now = currentTimeUtc ?? DateTime.UtcNow;

        if (string.IsNullOrWhiteSpace(request.Title))
            return new(false, "empty_title", "Назва завдання не може бути порожньою.", null);

        if (request.Deadline == default || request.Deadline.ToUniversalTime() <= now)
            return new(false, "invalid_deadline", "Дата дедлайну має бути коректною та в майбутньому.", null);

        var subject = subjectRepo.GetById(request.SubjectId);
        if (subject is null)
            return new(false, "subject_not_found", "Обраний навчальний предмет не існує.", null);

        var task = new TaskItem
        {
            SubjectId = subject.Id,
            Title = request.Title.Trim(),
            Deadline = request.Deadline.ToUniversalTime(),
            Status = TaskStatus.Pending
        };

        var saved = taskRepo.Add(task);
        return new(true, null, null, ToDto(saved, subject.Name));
    }

    public TaskOperationResult UpdateTask(int taskId, UpdateTaskRequest request, DateTime? currentTimeUtc = null)
    {
        var now = currentTimeUtc ?? DateTime.UtcNow;

        if (string.IsNullOrWhiteSpace(request.Title))
            return new(false, "empty_title", "Назва завдання не може бути порожньою.", null);

        if (request.Deadline == default || request.Deadline.ToUniversalTime() <= now)
            return new(false, "invalid_deadline", "Дата дедлайну має бути коректною та в майбутньому.", null);

        var task = taskRepo.GetById(taskId);
        if (task is null)
            return new(false, "task_not_found", "Завдання з вказаним ID не знайдено.", null);

        var subject = subjectRepo.GetById(request.SubjectId);
        if (subject is null)
            return new(false, "subject_not_found", "Обраний навчальний предмет не існує.", null);

        task.Title = request.Title.Trim();
        task.SubjectId = subject.Id;
        task.Deadline = request.Deadline.ToUniversalTime();
        taskRepo.Update(task);

        return new(true, null, null, ToDto(task, subject.Name));
    }

    public TaskOperationResult DeleteTask(int taskId)
    {
        var task = taskRepo.GetById(taskId);
        if (task is null)
            return new(false, "task_not_found", "Завдання з вказаним ID не знайдено.", null);

        var subjectName = subjectRepo.GetById(task.SubjectId)?.Name ?? "Невідомий предмет";
        taskRepo.Delete(taskId);

        return new(true, null, null, ToDto(task, subjectName));
    }

    private static TaskDto ToDto(TaskItem task, string subjectName) =>
        new(task.Id, task.SubjectId, subjectName, task.Title, task.Deadline, task.Status);
}