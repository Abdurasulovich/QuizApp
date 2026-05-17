using Quiz.Models;

namespace Quiz.Services;

public interface IProgressService
{
    Task<UserProgress> GetOrCreateAsync(int sectionId);
    Task SaveAsync(UserProgress progress);
    Task ResetAsync(int sectionId);
}
