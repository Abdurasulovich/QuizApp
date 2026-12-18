namespace Quiz.Services;

public interface IDriveService
{
    /// <summary>Lists the test files (.docx and Google Docs) in the configured folder.</summary>
    Task<List<DriveFile>> ListTestFilesAsync(CancellationToken ct = default);

    /// <summary>Downloads a file as .docx bytes (Google Docs are exported to .docx).</summary>
    Task<byte[]> DownloadDocxAsync(DriveFile file, CancellationToken ct = default);
}

public record DriveFile(string Id, string Name, string MimeType, string Version);

/// <summary>Drive answered, but with an error (bad key, folder not shared, ...).</summary>
public class DriveException(string message) : Exception(message);
