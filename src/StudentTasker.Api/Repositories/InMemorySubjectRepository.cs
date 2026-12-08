using StudentTasker.Api.Models;

namespace StudentTasker.Api.Repositories;

public sealed class InMemorySubjectRepository(InMemoryStore store) : ISubjectRepository
{
    public IReadOnlyList<Subject> GetAll()
    {
        lock (store.SyncRoot)
        {
            return store.Subjects.ToList();
        }
    }

    public Subject? GetById(int id)
    {
        lock (store.SyncRoot)
        {
            return store.Subjects.FirstOrDefault(s => s.Id == id);
        }
    }

    public bool ExistsByName(string name)
    {
        lock (store.SyncRoot)
        {
            return store.Subjects.Any(s => string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase));
        }
    }

    public Subject Add(Subject subject)
    {
        lock (store.SyncRoot)
        {
            subject.Id = store.NextSubjectId();
            store.Subjects.Add(subject);
            return subject;
        }
    }
}