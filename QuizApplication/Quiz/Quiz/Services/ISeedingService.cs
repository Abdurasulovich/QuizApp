namespace Quiz.Services;

public interface ISeedingService
{
    Task<bool> IsSeededAsync();
    Task SeedAsync(IProgress<SeedProgress>? progress = null, CancellationToken ct = default);
}

public record SeedProgress(string Stage, int Current, int Total);
