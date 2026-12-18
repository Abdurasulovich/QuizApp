using System.ComponentModel.DataAnnotations;

namespace Quiz.Models;

public class Question
{
    [Key]
    public int Id { get; set; }

    public int SubjectId { get; set; }
    public Subject Subject { get; set; } = null!;

    /// <summary>1-based position of the question in the source document.</summary>
    public int Order { get; set; }

    [Required]
    public string Text { get; set; } = string.Empty;

    public List<AnswerOption> Options { get; set; } = new();
}
