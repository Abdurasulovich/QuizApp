using Microsoft.EntityFrameworkCore;
using Quiz.Data;
using Quiz.Models;

namespace Quiz.Services;

public class ProgressService : IProgressService
{
    private readonly IDbContextFactory<QuizDbContext> _factory;

    public ProgressService(IDbContextFactory<QuizDbContext> factory)
    {
        _factory = factory;
    }

    public async Task<UserProgress> GetOrCreateAsync(int sectionId)
    {
        await using var db = await _factory.CreateDbContextAsync();
        var existing = await db.Progress.AsNoTracking().FirstOrDefaultAsync(p => p.SectionId == sectionId);
        if (existing is not null) return existing;

        return new UserProgress
        {
            SectionId = sectionId,
            LastQuestionIndex = 0,
            CorrectCount = 0,
            WrongCount = 0,
            IsCompleted = false,
            AnswersJson = "{}",
            UpdatedAt = DateTime.UtcNow
        };
    }

    public async Task SaveAsync(UserProgress progress)
    {
        await using var db = await _factory.CreateDbContextAsync();
        progress.UpdatedAt = DateTime.UtcNow;
        if (progress.Id == 0)
            db.Progress.Add(progress);
        else
            db.Progress.Update(progress);
        await db.SaveChangesAsync();
    }

    public async Task ResetAsync(int sectionId)
    {
        await using var db = await _factory.CreateDbContextAsync();
        var existing = await db.Progress.FirstOrDefaultAsync(p => p.SectionId == sectionId);
        if (existing is null) return;
        db.Progress.Remove(existing);
        await db.SaveChangesAsync();
    }
}
