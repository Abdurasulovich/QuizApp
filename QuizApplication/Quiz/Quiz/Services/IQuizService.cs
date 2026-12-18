using Quiz.Models;

namespace Quiz.Services;

public interface IQuizService
{
    Task<List<Subject>> GetSubjectsAsync();
    Task<Subject?> GetSubjectAsync(int subjectId);

    /// <summary>
    /// Questions for one test. count null (or ≥ all) means every question;
    /// a smaller count picks that many at random.
    /// </summary>
    Task<List<Question>> GetQuestionsForTestAsync(int subjectId, int? count, bool shuffle);
}
