using Microsoft.EntityFrameworkCore;
using Quiz.Data;
using Quiz.Models;

namespace Quiz.Services;

public class ResultService : IResultService
{
    private readonly IDbContextFactory<QuizDbContext> _factory;

    public ResultService(IDbContextFactory<QuizDbContext> factory)
    {
        _factory = factory;
    }

    public async Task<TestResult> SaveAsync(TestResult result)
    {
        await using var db = await _factory.CreateDbContextAsync();
        db.Results.Add(result);
        await db.SaveChangesAsync();
        return result;
    }

    public async Task<TestResult?> GetAsync(int id)
    {
        await using var db = await _factory.CreateDbContextAsync();
        return await db.Results.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id);
    }

    public async Task<List<TestResult>> GetAllAsync()
    {
        await using var db = await _factory.CreateDbContextAsync();
        return await db.Results
            .OrderByDescending(r => r.FinishedAt)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<Dictionary<int, TestResult>> GetLatestBySubjectAsync()
    {
        var all = await GetAllAsync();
        return all
            .GroupBy(r => r.SubjectId)
            .ToDictionary(g => g.Key, g => g.First());
    }

    public async Task DeleteAllAsync()
    {
        await using var db = await _factory.CreateDbContextAsync();
        await db.Results.ExecuteDeleteAsync();
    }
}
