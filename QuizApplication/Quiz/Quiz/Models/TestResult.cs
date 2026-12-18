using System.ComponentModel.DataAnnotations;

namespace Quiz.Models;

/// <summary>A finished test. Kept even if the subject later disappears from Drive.</summary>
public class TestResult
{
    [Key]
    public int Id { get; set; }

    public int SubjectId { get; set; }

    [Required]
    public string SubjectTitle { get; set; } = string.Empty;

    public int TotalQuestions { get; set; }
    public int CorrectCount { get; set; }
    public int WrongCount { get; set; }
    public int UnansweredCount { get; set; }
    public double Percentage { get; set; }
    public bool Shuffled { get; set; }

    /// <summary>Local device time.</summary>
    public DateTime StartedAt { get; set; }

    /// <summary>Local device time.</summary>
    public DateTime FinishedAt { get; set; }
}
