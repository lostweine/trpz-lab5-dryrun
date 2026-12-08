using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace StudentTasker.Api.Data;

public sealed class StudentTaskerDbContextFactory : IDesignTimeDbContextFactory<StudentTaskerDbContext>
{
    public StudentTaskerDbContext CreateDbContext(string[] args)
    {
        var dbPath = GetDefaultDatabasePath();
        var optionsBuilder = new DbContextOptionsBuilder<StudentTaskerDbContext>();
        optionsBuilder.UseSqlite($"Data Source={dbPath}");

        return new StudentTaskerDbContext(optionsBuilder.Options);
    }

    public static string GetDefaultDatabasePath()
    {
        var folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "StudentTasker");
        Directory.CreateDirectory(folder);
        return Path.Combine(folder, "studenttasker.db");
    }
}