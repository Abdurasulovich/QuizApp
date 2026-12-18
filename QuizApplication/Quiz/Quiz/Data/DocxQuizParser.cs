using System.Text;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace Quiz.Data;

public static class DocxQuizParser
{
    private const string QuestionSeparator = "+++++";
    private const string OptionSeparator = "=====";
    private const string CorrectMarker = "#";

    /// <summary>Parses a .docx file given as bytes (e.g. downloaded from Google Drive).</summary>
    public static List<ParsedQuestion> Parse(byte[] docxBytes)
    {
        using var ms = new MemoryStream(docxBytes, writable: false);
        return ParseText(ExtractText(ms));
    }

    private static string ExtractText(Stream docxStream)
    {
        using var doc = WordprocessingDocument.Open(docxStream, false);
        var body = doc.MainDocumentPart?.Document.Body;
        if (body is null) return string.Empty;

        var sb = new StringBuilder(capacity: 1 << 16);
        foreach (var para in body.Descendants<Paragraph>())
        {
            foreach (var run in para.Descendants<Text>())
                sb.Append(run.Text);
            sb.Append('\n');
        }
        return sb.ToString();
    }

    public static List<ParsedQuestion> ParseText(string fullText)
    {
        var result = new List<ParsedQuestion>(capacity: 1600);

        var blocks = fullText.Split(
            new[] { QuestionSeparator },
            StringSplitOptions.RemoveEmptyEntries);

        foreach (var rawBlock in blocks)
        {
            var block = rawBlock.Trim();
            if (block.Length == 0) continue;

            var parts = block.Split(new[] { OptionSeparator }, StringSplitOptions.None);
            if (parts.Length < 2) continue;

            string questionText = parts[0].Trim();
            if (questionText.Length == 0) continue;

            var options = new List<ParsedOption>(capacity: 6);
            for (int i = 1; i < parts.Length; i++)
            {
                string opt = parts[i].Trim();
                if (opt.Length == 0) continue;

                bool isCorrect = opt.StartsWith(CorrectMarker);
                if (isCorrect) opt = opt.Substring(CorrectMarker.Length).Trim();
                if (opt.Length == 0) continue;

                options.Add(new ParsedOption(opt, isCorrect));
            }

            if (options.Count < 2) continue;
            if (!options.Any(o => o.IsCorrect)) continue;

            result.Add(new ParsedQuestion(questionText, options));
        }

        return result;
    }
}
