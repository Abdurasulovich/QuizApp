using Microsoft.EntityFrameworkCore;
using Quiz.Data;
using Quiz.Models;

namespace Quiz.Services;

public class SubjectSyncService : ISubjectSyncService
{
    private readonly IDbContextFactory<QuizDbContext> _factory;
    private readonly IDriveService _drive;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private bool _dbReady;

    public SyncResult? LastResult { get; private set; }

    public SubjectSyncService(IDbContextFactory<QuizDbContext> factory, IDriveService drive)
    {
        _factory = factory;
        _drive = drive;
    }

    public async Task EnsureDatabaseAsync()
    {
        if (_dbReady) return;

        // Old builds kept a different schema in quiz.db; it only held bundled questions.
        try
        {
            if (File.Exists(QuizDbContext.LegacyDbPath))
                File.Delete(QuizDbContext.LegacyDbPath);
        }
        catch
        {
            // Not important if it stays.
        }

        await using var db = await _factory.CreateDbContextAsync();
        await db.Database.EnsureCreatedAsync();
        _dbReady = true;
    }

    public async Task<SyncResult> SyncAsync(IProgress<SyncProgress>? progress = null, CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct);
        try
        {
            LastResult = await SyncCoreAsync(progress, ct);
            return LastResult;
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<SyncResult> SyncCoreAsync(IProgress<SyncProgress>? progress, CancellationToken ct)
    {
        await EnsureDatabaseAsync();

        progress?.Report(new SyncProgress("Testlar ro'yxati olinmoqda...", 0, 1));

        List<DriveFile> files;
        try
        {
            files = await _drive.ListTestFilesAsync(ct);
        }
        catch (DriveException ex)
        {
            return Failed(ex.Message);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException)
        {
            return Failed("Internetga ulanib bo'lmadi.");
        }

        await using var db = await _factory.CreateDbContextAsync(ct);
        var local = await db.Subjects.ToDictionaryAsync(s => s.SourceId, ct);

        var warnings = new List<string>();
        int added = 0, updated = 0, removed = 0;

        // 1. Subjects whose file was removed from the folder.
        var remoteIds = files.Select(f => f.Id).ToHashSet();
        foreach (var gone in local.Values.Where(s => !remoteIds.Contains(s.SourceId)).ToList())
        {
            await db.Subjects.Where(s => s.Id == gone.Id).ExecuteDeleteAsync(ct);
            local.Remove(gone.SourceId);
            removed++;
        }

        // 2. New or changed files.
        var toDownload = files
            .Where(f => !local.TryGetValue(f.Id, out var s) || s.Version != f.Version || s.Title != TitleFromFileName(f.Name))
            .ToList();

        for (int i = 0; i < toDownload.Count; i++)
        {
            var file = toDownload[i];
            string title = TitleFromFileName(file.Name);
            progress?.Report(new SyncProgress($"Yuklanmoqda: {title}", i, toDownload.Count));

            List<ParsedQuestion> parsed;
            try
            {
                byte[] bytes = await _drive.DownloadDocxAsync(file, ct);
                parsed = await Task.Run(() => DocxQuizParser.Parse(bytes), ct);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException)
            {
                warnings.Add($"{title}: yuklab bo'lmadi (internet).");
                continue;
            }
            catch (Exception ex)
            {
                warnings.Add($"{title}: fayl o'qilmadi ({ex.Message}).");
                continue;
            }

            if (parsed.Count == 0)
            {
                warnings.Add($"{title}: savollar topilmadi (+++++ / ===== / # formatini tekshiring).");
                continue;
            }

            bool isNew = !local.TryGetValue(file.Id, out var subject);

            await using var tx = await db.Database.BeginTransactionAsync(ct);
            if (isNew)
            {
                subject = new Subject { SourceId = file.Id };
                db.Subjects.Add(subject);
            }
            else
            {
                await db.Questions.Where(q => q.SubjectId == subject!.Id).ExecuteDeleteAsync(ct);
            }

            subject!.Title = title;
            subject.Version = file.Version;
            subject.QuestionCount = parsed.Count;
            subject.SyncedAt = DateTime.Now;
            await db.SaveChangesAsync(ct);

            var questions = parsed.Select((p, idx) => new Question
            {
                SubjectId = subject.Id,
                Order = idx + 1,
                Text = p.Text,
                Options = p.Options
                    .Select(o => new AnswerOption { Text = o.Text, IsCorrect = o.IsCorrect })
                    .ToList()
            });
            db.Questions.AddRange(questions);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            db.ChangeTracker.Clear();
            local[file.Id] = subject;

            if (isNew) added++; else updated++;
        }

        progress?.Report(new SyncProgress("Tayyor", toDownload.Count, Math.Max(1, toDownload.Count)));
        return new SyncResult(true, added, updated, removed, warnings, null);
    }

    private static SyncResult Failed(string error) =>
        new(false, 0, 0, 0, Array.Empty<string>(), error);

    /// <summary>"Tadqiqot_usullari.docx" → "Tadqiqot usullari".</summary>
    public static string TitleFromFileName(string fileName)
    {
        string name = fileName.EndsWith(".docx", StringComparison.OrdinalIgnoreCase)
            ? fileName[..^5]
            : fileName;
        name = name.Replace('_', ' ').Trim();
        return name.Length == 0 ? fileName : name;
    }
}
