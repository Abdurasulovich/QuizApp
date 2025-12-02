using Quiz.ViewModels.Models;

namespace Quiz.Services;

public class QuizInitializationService
{
    private readonly DatabaseService _databaseService;
    private readonly DocxParserService _docxParserService;

    // Raw fayllar nomi va fan nomi
    private readonly Dictionary<string, string> _subjectFiles = new()
    {
        { "Mintaqaviy iqtisodiyot", "mintaqaviy_iqtisodiyot.docx" },
        { "Iqtisodiy sotsiologiya", "iqtisodiy_sotsiologiya.docx" },
        { "Global iqtisodiy rivojlanish", "global_iqtisodiyot.docx" },
        { "Sanoat iqtisodiyoti", "sanoat_iqtisodiyot.docx" },
    };

    public QuizInitializationService(DatabaseService databaseService, DocxParserService docxParserService)
    {
        _databaseService = databaseService;
        _docxParserService = docxParserService;
    }

    public async Task InitializeQuestionsAsync()
    {
        try
        {
            // Agar database bo'sh bo'lsa, fayllarni o'qish
            var isEmpty = await _databaseService.IsDatabaseEmptyAsync();

            if (!isEmpty)
            {
                System.Diagnostics.Debug.WriteLine("Database already has data, skipping initialization");
                return;
            }

            System.Diagnostics.Debug.WriteLine("Starting database initialization...");

            foreach (var subject in _subjectFiles)
            {
                try
                {
                    var subjectName = subject.Key;
                    var fileName = subject.Value;

                    System.Diagnostics.Debug.WriteLine($"Processing subject: {subjectName}");

                    // Subject yaratish
                    var subjectEntity = new SubjectEntity
                    {
                        Name = subjectName,
                        FileName = fileName,
                        CreatedAt = DateTime.Now
                    };

                    await _databaseService.SaveSubjectAsync(subjectEntity);

                    // DOCX fayldan savollarni o'qish
                    var questions = await _docxParserService.ParseDocxFileAsync(fileName, subjectEntity.Id);

                    if (questions.Any())
                    {
                        await _databaseService.SaveQuestionsAsync(questions);

                        // Subject dagi savollar sonini yangilash
                        subjectEntity.TotalQuestions = questions.Count;
                        await _databaseService.SaveSubjectAsync(subjectEntity);

                        System.Diagnostics.Debug.WriteLine($"Saved {questions.Count} questions for {subjectName}");
                    }
                    else
                    {
                        System.Diagnostics.Debug.WriteLine($"No questions found in {fileName}");
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Error processing subject {subject.Key}: {ex.Message}");
                }
            }

            System.Diagnostics.Debug.WriteLine("Database initialization completed");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error initializing database: {ex.Message}");
            System.Diagnostics.Debug.WriteLine($"Stack: {ex.StackTrace}");
        }
    }

    public async Task<bool> AreQuestionsLoadedAsync()
    {
        return !await _databaseService.IsDatabaseEmptyAsync();
    }
}
