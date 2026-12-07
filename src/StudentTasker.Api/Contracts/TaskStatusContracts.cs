using TaskStatus = StudentTasker.Api.Models.TaskStatus;

namespace StudentTasker.Api.Contracts;

public sealed record ChangeTaskStatusRequest(TaskStatus? NewStatus);

public sealed record TaskStatusResult(
    bool Success,
    string? ErrorCode,
    string? ErrorMessage,
    TaskDto? Task);