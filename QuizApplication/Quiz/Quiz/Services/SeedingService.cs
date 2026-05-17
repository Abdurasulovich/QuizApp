using Microsoft.EntityFrameworkCore;
using Quiz.Data;
using Quiz.Models;

namespace Quiz.Services;

public class SeedingService : ISeedingService
{
    private const string DocxAssetName = "For_quiz.docx";
    private const int QuestionsPerSection = 50;

    private readonly IDbContextFactory<QuizDbContext> _factory;

    public SeedingService(IDbContextFactory<QuizDbContext> factory)
    {
        _factory = factory;
    }

    public async Task<bool> IsSeededAsync()
    {
        await using var db = await _factory.CreateDbContextAsync();
        await db.Database.EnsureCreatedAsync();
        return await db.Questions.AnyAsync();
    }

    public async Task SeedAsync(IProgress<SeedProgress>? progress = null, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        await db.Database.EnsureCreatedAsync(ct);

        if (await db.Questions.AnyAsync(ct)) return;

        progress?.Report(new SeedProgress("Faylni o'qish", 0, 1));
        var parsed = await DocxQuizParser.ParseAsync(DocxAssetName);

        int total = parsed.Count;
        if (total == 0) return;

        int sectionCount = (int)Math.Ceiling(total / (double)QuestionsPerSection);

        var sections = new List<QuizSection>(sectionCount);
        for (int i = 0; i < sectionCount; i++)
        {
            int start = i * QuestionsPerSection + 1;
            int end = Math.Min(start + QuestionsPerSection - 1, total);
            sections.Add(new QuizSection
            {
                Title = $"{start}-{end}",
                StartIndex = start,
                EndIndex = end
            });
        }

        await using var tx = await db.Database.BeginTransactionAsync(ct);

        db.Sections.AddRange(sections);
        await db.SaveChangesAsync(ct);

        progress?.Report(new SeedProgress("Savollarni saqlash", 0, total));

        const int batchSize = 100;
        for (int batchStart = 0; batchStart < total; batchStart += batchSize)
        {
            int batchEnd = Math.Min(batchStart + batchSize, total);
            for (int i = batchStart; i < batchEnd; i++)
            {
                var p = parsed[i];
                int sectionIdx = i / QuestionsPerSection;
                int order = (i % QuestionsPerSection) + 1;

                var q = new Question
                {
                    SectionId = sections[sectionIdx].Id,
                    OrderInSection = order,
                    Text = p.Text,
                    Options = p.Options
                        .Select(o => new AnswerOption { Text = o.Text, IsCorrect = o.IsCorrect })
                        .ToList()
                };
                db.Questions.Add(q);
            }
            await db.SaveChangesAsync(ct);
            progress?.Report(new SeedProgress("Savollarni saqlash", batchEnd, total));
        }

        await tx.CommitAsync(ct);
        progress?.Report(new SeedProgress("Tayyor", total, total));
    }
}
