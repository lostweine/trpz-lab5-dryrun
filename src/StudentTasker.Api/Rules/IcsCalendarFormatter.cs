using System.Text;
using StudentTasker.Api.Contracts;
using TaskStatus = StudentTasker.Api.Models.TaskStatus;

namespace StudentTasker.Api.Rules;

public static class IcsCalendarFormatter
{
    // RFC 5545: рядки завершуються CRLF і не довші за 75 октетів (UTF-8).
    private const string Crlf = "\r\n";
    private const int MaxLineOctets = 75;

    public static string FormatTasks(IEnumerable<TaskDto> tasks, DateTime generatedAtUtc)
    {
        var sb = new StringBuilder();
        AppendLine(sb, "BEGIN:VCALENDAR");
        AppendLine(sb, "VERSION:2.0");
        AppendLine(sb, "PRODID:-//StudentTasker//TR-43//UK");
        AppendLine(sb, "CALSCALE:GREGORIAN");

        var stamp = FormatUtc(generatedAtUtc);

        foreach (var task in tasks.Where(t => t.Status != TaskStatus.Completed))
        {
            var due = FormatUtc(task.Deadline);
            AppendLine(sb, "BEGIN:VEVENT");
            AppendLine(sb, $"UID:studenttasker-task-{task.Id}@tr43.local");
            AppendLine(sb, $"DTSTAMP:{stamp}");
            AppendLine(sb, $"DTSTART:{due}");
            AppendLine(sb, $"DTEND:{due}");
            AppendLine(sb, $"SUMMARY:{EscapeIcsText($"[{task.SubjectName}] {task.Title}")}");
            // Для VEVENT допустимі лише TENTATIVE, CONFIRMED, CANCELLED
            // (NEEDS-ACTION існує тільки для VTODO), тому прострочене завдання
            // позначаємо категорією, а статус залишаємо CONFIRMED.
            AppendLine(sb, "STATUS:CONFIRMED");
            if (task.Status == TaskStatus.Overdue)
                AppendLine(sb, "CATEGORIES:OVERDUE");
            AppendLine(sb, "END:VEVENT");
        }

        AppendLine(sb, "END:VCALENDAR");
        return sb.ToString();
    }

    private static string FormatUtc(DateTime value)
    {
        // Unspecified вважаємо UTC, щоб результат не залежав від часового поясу сервера.
        var utc = value.Kind == DateTimeKind.Unspecified
            ? DateTime.SpecifyKind(value, DateTimeKind.Utc)
            : value.ToUniversalTime();
        return utc.ToString("yyyyMMdd'T'HHmmss'Z'");
    }

    private static string EscapeIcsText(string value) =>
        value.Replace("\\", "\\\\")
             .Replace(";", "\\;")
             .Replace(",", "\\,")
             .Replace("\r\n", "\\n")
             .Replace("\n", "\\n")
             .Replace("\r", "\\n");

    // Складає довгий рядок за правилом RFC 5545: продовження починається з пробілу.
    // Різання виконується по символах Unicode, тому багатобайтові літери не розриваються.
    private static void AppendLine(StringBuilder sb, string line)
    {
        var octets = 0;
        foreach (var rune in line.EnumerateRunes())
        {
            var size = rune.Utf8SequenceLength;
            if (octets + size > MaxLineOctets)
            {
                sb.Append(Crlf).Append(' ');
                octets = 1; // початковий пробіл входить до ліміту рядка
            }

            sb.Append(rune.ToString());
            octets += size;
        }

        sb.Append(Crlf);
    }
}
