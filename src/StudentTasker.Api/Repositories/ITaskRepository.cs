using StudentTasker.Api.Models;

namespace StudentTasker.Api.Repositories;

public interface ITaskRepository
{
    IReadOnlyList<TaskItem> GetAll();
    TaskItem? GetById(int id);
    TaskItem Add(TaskItem task);
    void Update(TaskItem task);
    bool Delete(int id);
}