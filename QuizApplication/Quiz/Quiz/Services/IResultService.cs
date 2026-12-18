using Quiz.Models;

namespace Quiz.Services;

public interface IResultService
{
    Task<TestResult> SaveAsync(TestResult result);
    Task<TestResult?> GetAsync(int id);

    /// <summary>All results, newest first.</summary>
    Task<List<TestResult>> GetAllAsync();

    /// <summary>Latest result for each subject id.</summary>
    Task<Dictionary<int, TestResult>> GetLatestBySubjectAsync();

    Task DeleteAllAsync();
}
