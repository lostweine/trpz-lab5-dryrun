namespace StudentTasker.Api.Models;

public sealed class TaskItem
{
    public int Id { get; set; }
    public int SubjectId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime Deadline { get; set; }
    public TaskStatus Status { get; set; } = TaskStatus.Pending;

    public Subject? Subject { get; set; }
}