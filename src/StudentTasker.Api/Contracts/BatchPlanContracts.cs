namespace StudentTasker.Api.Contracts;

public sealed record BatchTaskItemInput(
    string? Title,
    string? Description,
    DateTime Deadline);

public sealed record CreateSubjectBatchPlanRequest(
    string? SubjectName,
    string? TeacherName,
    IReadOnlyList<BatchTaskItemInput>? Tasks);

public sealed record SubjectBatchPlanDto(
    int SubjectId,
    string SubjectName,
    string TeacherName,
    IReadOnlyList<TaskDto> Tasks,
    IReadOnlyList<string> Warnings);

public sealed record SubjectBatchPlanResult(
    bool Success,
    string? ErrorCode,
    string? ErrorMessage,
    SubjectBatchPlanDto? Plan);