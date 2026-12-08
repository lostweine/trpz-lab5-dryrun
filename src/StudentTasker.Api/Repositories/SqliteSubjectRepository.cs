using Microsoft.EntityFrameworkCore;
using StudentTasker.Api.Data;
using StudentTasker.Api.Models;

namespace StudentTasker.Api.Repositories;

public sealed class SqliteSubjectRepository(StudentTaskerDbContext db) : ISubjectRepository
{
    public IReadOnlyList<Subject> GetAll() =>
        db.Subjects.AsNoTracking().OrderBy(s => s.Id).ToList();

    public Subject? GetById(int id) =>
        db.Subjects.AsNoTracking().FirstOrDefault(s => s.Id == id);

    public bool ExistsByName(string name) =>
        db.Subjects.AsNoTracking().Any(s => s.Name.ToLower() == name.ToLower());

    public Subject Add(Subject subject)
    {
        db.Subjects.Add(subject);
        db.SaveChanges();
        return subject;
    }
}