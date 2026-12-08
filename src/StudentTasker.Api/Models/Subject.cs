namespace StudentTasker.Api.Models;

public sealed class Subject
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string TeacherName { get; set; } = string.Empty;

    public List<TaskItem> Tasks { get; set; } = [];
}