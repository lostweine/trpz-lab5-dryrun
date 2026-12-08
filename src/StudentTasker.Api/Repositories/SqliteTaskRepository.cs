using Microsoft.EntityFrameworkCore;
using StudentTasker.Api.Data;
using StudentTasker.Api.Models;

namespace StudentTasker.Api.Repositories;

public sealed class SqliteTaskRepository(StudentTaskerDbContext db) : ITaskRepository
{
    public IReadOnlyList<TaskItem> GetAll() =>
        db.Tasks.AsNoTracking().OrderBy(t => t.Deadline).ToList();

    public TaskItem? GetById(int id) =>
        db.Tasks.FirstOrDefault(t => t.Id == id);

    public TaskItem Add(TaskItem task)
    {
        db.Tasks.Add(task);
        db.SaveChanges();
        return task;
    }

    public void Update(TaskItem task)
    {
        var existing = db.Tasks.FirstOrDefault(t => t.Id == task.Id);
        if (existing is null) return;

        existing.Title = task.Title;
        existing.SubjectId = task.SubjectId;
        existing.Deadline = task.Deadline;
        existing.Status = task.Status;
        db.SaveChanges();
    }

    public bool Delete(int id)
    {
        var existing = db.Tasks.FirstOrDefault(t => t.Id == id);
        if (existing is null) return false;

        db.Tasks.Remove(existing);
        db.SaveChanges();
        return true;
    }
}