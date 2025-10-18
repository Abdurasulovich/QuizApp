using Quiz.ViewModels.Models;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using System.Text;

namespace Quiz.Services;

public class DocxParserService
{
    public async Task<List<QuestionEntity>> ParseDocxFileAsync(string filePath, int subjectId)
    {
        var questions = new List<QuestionEntity>();

        try
        {
            using var stream = await FileSystem.OpenAppPackageFileAsync(filePath);
            using var memoryStream = new MemoryStream();
            await stream.CopyToAsync(memoryStream);
            memoryStream.Position = 0;

            using var doc = WordprocessingDocument.Open(memoryStream, false);
            var body = doc.MainDocumentPart?.Document?.Body;

            if (body == null)
                return questions;

            var fullText = GetDocumentText(body);
            questions = ParseQuestionsFromText(fullText, subjectId);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error parsing DOCX: {ex.Message}");
        }

        return questions;
    }

    private string GetDocumentText(Body body)
    {
        var sb = new StringBuilder();

        foreach (var element in body.Elements())
        {
            if (element is Paragraph paragraph)
            {
                var text = paragraph.InnerText;
                if (!string.IsNullOrWhiteSpace(text))
                {
                    sb.AppendLine(text);
                }
            }
        }

        return sb.ToString();
    }

    private List<QuestionEntity> ParseQuestionsFromText(string text, int subjectId)
    {
        var questions = new List<QuestionEntity>();

        // Savollarni +++++ bilan ajratish
        var questionBlocks = text.Split(new[] { "+++++" }, StringSplitOptions.RemoveEmptyEntries);

        int orderIndex = 1;

        foreach (var block in questionBlocks)
        {
            if (string.IsNullOrWhiteSpace(block))
                continue;

            try
            {
                var question = ParseSingleQuestion(block.Trim(), subjectId, orderIndex);
                if (question != null)
                {
                    questions.Add(question);
                    orderIndex++;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error parsing question block: {ex.Message}");
            }
        }

        return questions;
    }

    private QuestionEntity ParseSingleQuestion(string block, int subjectId, int orderIndex)
    {
        // Variantlarni ===== bilan ajratish
        var parts = block.Split(new[] { "=====" }, StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length < 3) // Kamida savol va 2 ta variant bo'lishi kerak
            return null;

        var question = new QuestionEntity
        {
            SubjectId = subjectId,
            OrderIndex = orderIndex,
            Text = parts[0].Trim()
        };

        var options = new List<string>();
        string correctAnswer = null;

        for (int i = 1; i < parts.Length; i++)
        {
            var option = parts[i].Trim();

            if (string.IsNullOrWhiteSpace(option))
                continue;

            // To'g'ri javobni tekshirish (# belgisi bilan)
            if (option.StartsWith("#"))
            {
                correctAnswer = option.Substring(1).Trim();
                options.Add(correctAnswer);
            }
            else
            {
                options.Add(option);
            }
        }

        // Variantlarni belgilash
        if (options.Count >= 2)
        {
            question.OptionA = options.Count > 0 ? options[0] : "";
            question.OptionB = options.Count > 1 ? options[1] : "";
            question.OptionC = options.Count > 2 ? options[2] : "";
            question.OptionD = options.Count > 3 ? options[3] : "";
            question.CorrectAnswer = correctAnswer ?? options[0];
        }
        else
        {
            return null; // Kamida 2 ta variant bo'lishi kerak
        }

        return question;
    }
}
