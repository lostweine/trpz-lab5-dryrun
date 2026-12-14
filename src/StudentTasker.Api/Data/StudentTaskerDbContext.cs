using Microsoft.EntityFrameworkCore;
using StudentTasker.Api.Models;

namespace StudentTasker.Api.Data;

public sealed class StudentTaskerDbContext(DbContextOptions<StudentTaskerDbContext> options)
    : DbContext(options)
{
    public DbSet<Subject> Subjects => Set<Subject>();
    public DbSet<TaskItem> Tasks => Set<TaskItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Subject>(entity =>
        {
            entity.ToTable("Subjects");
            entity.HasKey(s => s.Id);
            entity.Property(s => s.Name).IsRequired().HasMaxLength(150);
            entity.Property(s => s.TeacherName).IsRequired().HasMaxLength(150);
            entity.HasIndex(s => s.Name).IsUnique();

            entity.HasData(
                new Subject { Id = 1, Name = "Технології розробки ПЗ", TeacherName = "Викладач ТРПЗ" },
                new Subject { Id = 2, Name = "Бази даних", TeacherName = "Викладач БД" }
            );
        });

        modelBuilder.Entity<TaskItem>(entity =>
        {
            entity.ToTable("Tasks");
            entity.HasKey(t => t.Id);
            entity.Property(t => t.Title).IsRequired().HasMaxLength(250);
            entity.Property(t => t.Description).HasMaxLength(1000).IsRequired(false);
            entity.Property(t => t.Deadline).IsRequired();
            entity.Property(t => t.Status).HasConversion<string>().IsRequired();

            entity.HasOne(t => t.Subject)
                  .WithMany(s => s.Tasks)
                  .HasForeignKey(t => t.SubjectId)
                  .OnDelete(DeleteBehavior.Restrict);
        });
    }
}