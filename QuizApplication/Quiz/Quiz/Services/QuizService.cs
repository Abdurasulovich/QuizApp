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

    public async Task<List<Subject>> GetSubjectsAsync()
    {
        await using var db = await _factory.CreateDbContextAsync();
        return await db.Subjects
            .OrderBy(s => s.Title)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<Subject?> GetSubjectAsync(int subjectId)
    {
        await using var db = await _factory.CreateDbContextAsync();
        return await db.Subjects.AsNoTracking().FirstOrDefaultAsync(s => s.Id == subjectId);
    }

    public async Task<List<Question>> GetQuestionsForTestAsync(int subjectId, int? count, bool shuffle)
    {
        await using var db = await _factory.CreateDbContextAsync();

        var ids = await db.Questions
            .Where(q => q.SubjectId == subjectId)
            .OrderBy(q => q.Order)
            .Select(q => q.Id)
            .ToListAsync();

        if (count is int n && n > 0 && n < ids.Count)
            ids = ids.OrderBy(_ => Random.Shared.Next()).Take(n).ToList();

        var byId = await db.Questions
            .Where(q => ids.Contains(q.Id))
            .Include(q => q.Options)
            .AsNoTracking()
            .ToDictionaryAsync(q => q.Id);

        var questions = ids.Where(byId.ContainsKey).Select(id => byId[id]);

        return shuffle
            ? questions.OrderBy(_ => Random.Shared.Next()).ToList()
            : questions.OrderBy(q => q.Order).ToList();
    }
}
