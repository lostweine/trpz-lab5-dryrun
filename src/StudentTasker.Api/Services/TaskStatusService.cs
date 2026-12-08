using StudentTasker.Api.Contracts;
using StudentTasker.Api.Repositories;
using TaskStatus = StudentTasker.Api.Models.TaskStatus;

namespace StudentTasker.Api.Services;

public sealed class TaskStatusService(ITaskRepository taskRepo, ISubjectRepository subjectRepo)
{
    public TaskStatusResult ToggleTaskStatus(int taskId)
    {
        var task = taskRepo.GetById(taskId);
        if (task is null)
            return new(false, "task_not_found", "Завдання з вказаним ID не знайдено.", null);

        task.Status = task.Status == TaskStatus.Completed
            ? TaskStatus.Pending
            : TaskStatus.Completed;

        taskRepo.Update(task);

        var subjectName = subjectRepo.GetById(task.SubjectId)?.Name ?? "Невідомий предмет";
        var dto = new TaskDto(task.Id, task.SubjectId, subjectName, task.Title, task.Deadline, task.Status);
        return new(true, null, null, dto);
    }

    public TaskStatusResult SetTaskStatus(int taskId, TaskStatus newStatus)
    {
        if (!Enum.IsDefined(newStatus))
            return new(false, "invalid_status", "Вказано некоректний статус завдання.", null);

        var task = taskRepo.GetById(taskId);
        if (task is null)
            return new(false, "task_not_found", "Завдання з вказаним ID не знайдено.", null);

        task.Status = newStatus;
        taskRepo.Update(task);

        var subjectName = subjectRepo.GetById(task.SubjectId)?.Name ?? "Невідомий предмет";
        var dto = new TaskDto(task.Id, task.SubjectId, subjectName, task.Title, task.Deadline, task.Status);
        return new(true, null, null, dto);
    }
}