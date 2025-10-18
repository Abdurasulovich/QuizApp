using Quiz.Services.Interfaces;
using Quiz.ViewModels.Models;
using SQLite;

namespace Quiz.Services;

public class QuizDatabase : IQuizDatabase
{
    readonly SQLiteAsyncConnection _database;

    public QuizDatabase(string dbPath)
    {
        _database = new SQLiteAsyncConnection(dbPath);
        _database.CreateTableAsync<Question>().Wait();
        _database.CreateTableAsync<UserAnswer>().Wait();
    }

    public async Task<List<Question>> GetQuestionsAsync() => await _database.Table<Question>().ToListAsync();

    public async Task<int> SaveUserAnswerAsync(UserAnswer answer) =>
        await _database.InsertAsync(answer);

    public async Task<List<UserAnswer>> GetUserAnswersByDateAsync(DateTime date) =>
        await _database.Table<UserAnswer>().Where(a => a.TestDate.Date == date.Date).ToListAsync();

    public async Task<List<DateTime>> GetAllTestDatesAsync()
    {
        var allAnswers = await _database.Table<UserAnswer>()
            .OrderByDescending(a => a.TestDate)
            .ToListAsync(); 

        return allAnswers
            .Select(a => a.TestDate.Date)
            .Distinct()
            .ToList();
    }
}