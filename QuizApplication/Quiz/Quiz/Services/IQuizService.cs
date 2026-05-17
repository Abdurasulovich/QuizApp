using Quiz.Models;

namespace Quiz.Services;

public interface IQuizService
{
    Task<List<QuizSection>> GetSectionsWithProgressAsync();
    Task<List<Question>> GetQuestionsForSectionAsync(int sectionId);
    Task<Question?> GetQuestionAsync(int questionId);
}
