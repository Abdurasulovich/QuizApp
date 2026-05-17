using System.ComponentModel.DataAnnotations;

namespace Quiz.Models;

public class UserProgress
{
    [Key]
    public int Id { get; set; }

    public int SectionId { get; set; }
    public QuizSection Section { get; set; } = null!;

    public int LastQuestionIndex { get; set; }
    public int CorrectCount { get; set; }
    public int WrongCount { get; set; }
    public bool IsCompleted { get; set; }

    public string AnswersJson { get; set; } = "{}";

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
