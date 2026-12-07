namespace StudentTasker.Api.Models;

public sealed class InMemoryStore
{
    public object SyncRoot { get; } = new();

    public List<Subject> Subjects { get; } =
    [
        new Subject { Id = 1, Name = "Технології розробки ПЗ", TeacherName = "Викладач ТРПЗ" },
        new Subject { Id = 2, Name = "Бази даних", TeacherName = "Викладач БД" }
    ];

    public List<TaskItem> Tasks { get; } = [];

    private int _nextSubjectId = 3;
    private int _nextTaskId = 1;

    public int NextSubjectId() => _nextSubjectId++;
    public int NextTaskId() => _nextTaskId++;
}