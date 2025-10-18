using Quiz.ViewModels.Models;

namespace Quiz.Services.Interfaces;

interface IQuizDatabase
{
    Task<List<Question>> GetQuestionsAsync();
    Task<int> SaveUserAnswerAsync(UserAnswer answer);
    Task<List<UserAnswer>> GetUserAnswersByDateAsync(DateTime date);
    Task<List<DateTime>> GetAllTestDatesAsync();
}
