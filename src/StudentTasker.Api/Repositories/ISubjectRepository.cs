using StudentTasker.Api.Models;

namespace StudentTasker.Api.Repositories;

public interface ISubjectRepository
{
    IReadOnlyList<Subject> GetAll();
    Subject? GetById(int id);
    bool ExistsByName(string name);
    Subject Add(Subject subject);
}