using System.Diagnostics;
using System.Text;
using Xunit;

namespace StudentTasker.Tests.Support;

/// <summary>
/// Запускає справжній консольний клієнт як окремий процес, подає йому введення користувача
/// і повертає все, що клієнт вивів на екран. Завдяки цьому характеризаційні тести
/// не залежать від внутрішньої структури клієнта.
/// </summary>
public static class ClientRunner
{
    public static async Task<string> RunAsync(string baseUrl, string input, string? workingDirectory = null)
    {
        var csproj = FindClientProject();

        var startInfo = new ProcessStartInfo(
            "dotnet", $"run --project \"{csproj}\" --no-build --no-launch-profile")
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            StandardInputEncoding = new UTF8Encoding(false),
            StandardOutputEncoding = Encoding.UTF8,
            WorkingDirectory = workingDirectory ?? AppContext.BaseDirectory
        };
        startInfo.Environment["API_BASE_URL"] = baseUrl;
        startInfo.Environment["DOTNET_NOLOGO"] = "1";

        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("Не вдалося запустити клієнт.");

        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();

        // Введення завжди має закінчуватися командою «0», інакше меню не завершиться.
        await process.StandardInput.WriteAsync(input);
        process.StandardInput.Close();

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        try
        {
            await process.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            throw new TimeoutException("Клієнт не завершився за 60 секунд. Чи закінчується введення командою 0?");
        }

        var output = await stdout;
        var errors = await stderr;
        Assert.True(string.IsNullOrWhiteSpace(errors), $"Клієнт записав у stderr: {errors}");
        return output;
    }

    private static string FindClientProject()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "src", "StudentTasker.Client", "StudentTasker.Client.csproj");
            if (File.Exists(candidate)) return candidate;
            dir = dir.Parent;
        }

        throw new FileNotFoundException("Не знайдено src/StudentTasker.Client/StudentTasker.Client.csproj.");
    }
}