using Microsoft.EntityFrameworkCore;
using Quiz.Models;

namespace Quiz.Data;

public class QuizDbContext : DbContext
{
    public DbSet<Subject> Subjects => Set<Subject>();
    public DbSet<Question> Questions => Set<Question>();
    public DbSet<AnswerOption> Options => Set<AnswerOption>();
    public DbSet<TestResult> Results => Set<TestResult>();

    // New file name: the schema changed, and EnsureCreated does not migrate old files.
    public static string DbPath => Path.Combine(FileSystem.AppDataDirectory, "quiz_v2.db");
    public static string LegacyDbPath => Path.Combine(FileSystem.AppDataDirectory, "quiz.db");

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.UseSqlite($"Data Source={DbPath};Foreign Keys=True");
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Subject>()
            .HasMany(s => s.Questions)
            .WithOne(q => q.Subject)
            .HasForeignKey(q => q.SubjectId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Subject>()
            .HasIndex(s => s.SourceId)
            .IsUnique();

        modelBuilder.Entity<Question>()
            .HasMany(q => q.Options)
            .WithOne(o => o.Question)
            .HasForeignKey(o => o.QuestionId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Question>()
            .HasIndex(q => new { q.SubjectId, q.Order });

        modelBuilder.Entity<TestResult>()
            .HasIndex(r => r.FinishedAt);
    }
}
