namespace StudentTasker.Client.Models;

public sealed record SubjectClientDto(int Id, string Name, string TeacherName);

public sealed record TaskClientDto(
    int Id, int SubjectId, string SubjectName, string Title, DateTime Deadline, string Status);

public sealed record BatchPlanClientDto(
    int SubjectId, string SubjectName, string TeacherName, List<TaskClientDto> Tasks, List<string> Warnings);

public sealed record ApiErrorClientDto(string Code, string Message);
