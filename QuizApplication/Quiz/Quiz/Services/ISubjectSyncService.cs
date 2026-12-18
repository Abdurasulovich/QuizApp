namespace Quiz.Services;

public interface ISubjectSyncService
{
    /// <summary>Creates the local database if needed.</summary>
    Task EnsureDatabaseAsync();

    /// <summary>Brings the local subjects in line with the Google Drive folder.</summary>
    Task<SyncResult> SyncAsync(IProgress<SyncProgress>? progress = null, CancellationToken ct = default);

    /// <summary>Result of the latest sync in this app session, or null.</summary>
    SyncResult? LastResult { get; }
}

public record SyncProgress(string Stage, int Current, int Total);

public record SyncResult(
    bool Success,
    int Added,
    int Updated,
    int Removed,
    IReadOnlyList<string> Warnings,
    string? Error)
{
    public bool Changed => Added + Updated + Removed > 0;
}
