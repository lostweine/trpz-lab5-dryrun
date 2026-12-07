using TaskStatus = StudentTasker.Api.Models.TaskStatus;

namespace StudentTasker.Api.Contracts;

public sealed record ApiError(string Code, string Message);

public sealed record CreateTaskRequest(string? Title, int SubjectId, DateTime Deadline);

public sealed record UpdateTaskRequest(string? Title, int SubjectId, DateTime Deadline);

public sealed record TaskDto(
    int Id,
    int SubjectId,
    string SubjectName,
    string Title,
    DateTime Deadline,
    TaskStatus Status);

public sealed record TaskOperationResult(
    bool Success,
    string? ErrorCode,
    string? ErrorMessage,
    TaskDto? Task);