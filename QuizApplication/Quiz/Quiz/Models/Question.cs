using System.ComponentModel.DataAnnotations;

namespace Quiz.Models;

public partial class Question
{
    [Key]
    public int Id { get; set; }

    public int SectionId { get; set; }
    public QuizSection Section { get; set; } = null!;

    public int OrderInSection { get; set; }

    [Required]
    public string Text { get; set; } = string.Empty;

    public List<AnswerOption> Options { get; set; } = new();
}
