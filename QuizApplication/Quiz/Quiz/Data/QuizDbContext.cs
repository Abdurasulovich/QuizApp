using Microsoft.EntityFrameworkCore;
using Quiz.Models;

namespace Quiz.Data;

public class QuizDbContext : DbContext
{
    public DbSet<QuizSection> Sections => Set<QuizSection>();
    public DbSet<Question> Questions => Set<Question>();
    public DbSet<AnswerOption> Options => Set<AnswerOption>();
    public DbSet<UserProgress> Progress => Set<UserProgress>();

    public static string DbPath => Path.Combine(FileSystem.AppDataDirectory, "quiz.db");

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.UseSqlite($"Data Source={DbPath}");
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<QuizSection>()
            .HasMany(s => s.Questions)
            .WithOne(q => q.Section)
            .HasForeignKey(q => q.SectionId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<QuizSection>()
            .HasOne(s => s.Progress)
            .WithOne(p => p.Section)
            .HasForeignKey<UserProgress>(p => p.SectionId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Question>()
            .HasMany(q => q.Options)
            .WithOne(o => o.Question)
            .HasForeignKey(o => o.QuestionId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Question>()
            .HasIndex(q => new { q.SectionId, q.OrderInSection });
    }
}
