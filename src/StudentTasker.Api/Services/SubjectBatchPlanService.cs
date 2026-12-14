using Microsoft.EntityFrameworkCore;
using StudentTasker.Api.Contracts;
using StudentTasker.Api.Data;
using StudentTasker.Api.Models;
using StudentTasker.Api.Rules;
using TaskStatus = StudentTasker.Api.Models.TaskStatus;

namespace StudentTasker.Api.Services;

public sealed class SubjectBatchPlanService(StudentTaskerDbContext db)
{
    public async Task<SubjectBatchPlanResult> CreateBatchPlanAsync(
        CreateSubjectBatchPlanRequest request,
        DateTime? currentTimeUtc = null,
        CancellationToken cancellationToken = default)
    {
        var now = currentTimeUtc ?? DateTime.UtcNow;

        var validation = StudyWorkloadRule.Evaluate(
            request.SubjectName,
            request.TeacherName,
            request.Tasks,
            now);

        if (!validation.IsAllowed)
            return new(false, validation.ErrorCode, validation.ErrorMessage, null);

        var normalizedName = request.SubjectName!.Trim();

        // SQLite lower()/ToLower() змінює регістр лише для ASCII, тому для кирилиці
        // порівняння в SQL не спрацьовує («бази даних» ≠ «Бази даних»).
        // Таблиця предметів невелика, тож порівнюємо в пам'яті без урахування регістру.
        var existingNames = await db.Subjects
            .AsNoTracking()
            .Select(s => s.Name)
            .ToListAsync(cancellationToken);

        var exists = existingNames.Any(n =>
            string.Equals(n.Trim(), normalizedName, StringComparison.OrdinalIgnoreCase));

        if (exists)
            return new(false, "duplicate_subject", $"Предмет «{normalizedName}» уже існує в системі.", null);

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var subject = new Subject
            {
                Name = normalizedName,
                TeacherName = request.TeacherName!.Trim()
            };

            db.Subjects.Add(subject);
            await db.SaveChangesAsync(cancellationToken);

            var taskEntities = request.Tasks!
                .Select(item => new TaskItem
                {
                    SubjectId = subject.Id,
                    Title = item.Title!.Trim(),
                    Description = string.IsNullOrWhiteSpace(item.Description) ? null : item.Description.Trim(),
                    // Той самий спосіб нормалізації, що й у правилі, щоб збережений час
                    // збігався з перевіреним незалежно від часового поясу сервера.
                    Deadline = StudyWorkloadRule.NormalizeToUtc(item.Deadline),
                    Status = TaskStatus.Pending
                })
                .OrderBy(t => t.Deadline)
                .ToList();

            db.Tasks.AddRange(taskEntities);
            await db.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            var taskDtos = taskEntities
                .Select(t => new TaskDto(t.Id, subject.Id, subject.Name, t.Title, t.Deadline, t.Status))
                .ToList();

            var planDto = new SubjectBatchPlanDto(
                subject.Id,
                subject.Name,
                subject.TeacherName,
                taskDtos,
                validation.Warnings);

            return new(true, null, null, planDto);
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync(cancellationToken);
            return new(false, "persistence_error", "Помилка транзакційного збереження контрольного плану в БД.", null);
        }
    }
}
