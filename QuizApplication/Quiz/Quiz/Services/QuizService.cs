using Microsoft.EntityFrameworkCore;
using Quiz.Data;
using Quiz.Models;

namespace Quiz.Services;

public class QuizService : IQuizService
{
    private readonly IDbContextFactory<QuizDbContext> _factory;

    public QuizService(IDbContextFactory<QuizDbContext> factory)
    {
        _factory = factory;
    }

    public async Task<List<QuizSection>> GetSectionsWithProgressAsync()
    {
        await using var db = await _factory.CreateDbContextAsync();
        return await db.Sections
            .Include(s => s.Progress)
            .OrderBy(s => s.StartIndex)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<List<Question>> GetQuestionsForSectionAsync(int sectionId)
    {
        await using var db = await _factory.CreateDbContextAsync();
        return await db.Questions
            .Where(q => q.SectionId == sectionId)
            .Include(q => q.Options)
            .Include(q=>q.Section)
            .OrderBy(q => q.OrderInSection)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<Question?> GetQuestionAsync(int questionId)
    {
        await using var db = await _factory.CreateDbContextAsync();
        return await db.Questions
            .Include(q => q.Options)
            .AsNoTracking()
            .FirstOrDefaultAsync(q => q.Id == questionId);
    }
}
