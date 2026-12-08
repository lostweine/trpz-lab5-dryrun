using StudentTasker.Api.Models;

namespace StudentTasker.Api.Repositories;

public sealed class InMemoryTaskRepository(InMemoryStore store) : ITaskRepository
{
    public IReadOnlyList<TaskItem> GetAll()
    {
        lock (store.SyncRoot)
        {
            return store.Tasks.ToList();
        }
    }

    public TaskItem? GetById(int id)
    {
        lock (store.SyncRoot)
        {
            return store.Tasks.FirstOrDefault(t => t.Id == id);
        }
    }

    public TaskItem Add(TaskItem task)
    {
        lock (store.SyncRoot)
        {
            task.Id = store.NextTaskId();
            store.Tasks.Add(task);
            return task;
        }
    }

    public void Update(TaskItem task)
    {
        lock (store.SyncRoot)
        {
            var existing = store.Tasks.FirstOrDefault(t => t.Id == task.Id);
            if (existing is not null)
            {
                existing.Title = task.Title;
                existing.SubjectId = task.SubjectId;
                existing.Deadline = task.Deadline;
                existing.Status = task.Status;
            }
        }
    }

    public bool Delete(int id)
    {
        lock (store.SyncRoot)
        {
            var existing = store.Tasks.FirstOrDefault(t => t.Id == id);
            if (existing is null) return false;
            store.Tasks.Remove(existing);
            return true;
        }
    }
}