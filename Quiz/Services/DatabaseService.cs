using Quiz.Services.Interfaces;
using Quiz.ViewModels.Models;
using SQLite;

namespace Quiz.Services;

public class DatabaseService
{
    private SQLiteAsyncConnection _database;
    private readonly string _dbPath;

    public DatabaseService()
    {
        _dbPath = Path.Combine(FileSystem.AppDataDirectory, "quiz.db3");
    }

    private async Task InitAsync()
    {
        if (_database != null)
            return;

        _database = new SQLiteAsyncConnection(_dbPath);

        await _database.CreateTableAsync<SubjectEntity>();
        await _database.CreateTableAsync<QuestionEntity>();
        await _database.CreateTableAsync<QuizResultEntity>();
    }

    // Subject CRUD
    public async Task<List<SubjectEntity>> GetAllSubjectsAsync()
    {
        await InitAsync();
        return await _database.Table<SubjectEntity>().ToListAsync();
    }

    public async Task<SubjectEntity> GetSubjectByNameAsync(string name)
    {
        await InitAsync();
        return await _database.Table<SubjectEntity>()
            .Where(s => s.Name == name)
            .FirstOrDefaultAsync();
    }

    public async Task<int> SaveSubjectAsync(SubjectEntity subject)
    {
        await InitAsync();

        if (subject.Id != 0)
            return await _database.UpdateAsync(subject);
        else
            return await _database.InsertAsync(subject);
    }

    // Question CRUD
    public async Task<List<QuestionEntity>> GetQuestionsBySubjectAsync(int subjectId)
    {
        await InitAsync();
        return await _database.Table<QuestionEntity>()
            .Where(q => q.SubjectId == subjectId)
            .OrderBy(q => q.OrderIndex)
            .ToListAsync();
    }

    public async Task<int> GetQuestionCountBySubjectAsync(int subjectId)
    {
        await InitAsync();
        return await _database.Table<QuestionEntity>()
            .Where(q => q.SubjectId == subjectId)
            .CountAsync();
    }

    public async Task<int> SaveQuestionAsync(QuestionEntity question)
    {
        await InitAsync();

        if (question.Id != 0)
            return await _database.UpdateAsync(question);
        else
            return await _database.InsertAsync(question);
    }

    public async Task<int> SaveQuestionsAsync(List<QuestionEntity> questions)
    {
        await InitAsync();
        return await _database.InsertAllAsync(questions);
    }

    // Quiz Result CRUD
    public async Task<int> SaveQuizResultAsync(QuizResultEntity result)
    {
        await InitAsync();
        return await _database.InsertAsync(result);
    }

    public async Task<List<QuizResultEntity>> GetQuizResultsBySubjectAsync(int subjectId)
    {
        await InitAsync();
        return await _database.Table<QuizResultEntity>()
            .Where(r => r.SubjectId == subjectId)
            .OrderByDescending(r => r.CompletedAt)
            .ToListAsync();
    }

    // Utility
    public async Task<bool> IsDatabaseEmptyAsync()
    {
        await InitAsync();
        var count = await _database.Table<SubjectEntity>().CountAsync();
        return count == 0;
    }

    public async Task ClearDatabaseAsync()
    {
        await InitAsync();
        await _database.DeleteAllAsync<QuizResultEntity>();
        await _database.DeleteAllAsync<QuestionEntity>();
        await _database.DeleteAllAsync<SubjectEntity>();
    }
}
