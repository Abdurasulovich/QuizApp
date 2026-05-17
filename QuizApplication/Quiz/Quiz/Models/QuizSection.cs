using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Quiz.Models;

public class QuizSection
{
    [Key]
    public int Id { get; set; }

    [Required]
    public string Title { get; set; } = string.Empty;

    public int StartIndex { get; set; }
    public int EndIndex { get; set; }

    public List<Question> Questions { get; set; } = new();
    public UserProgress? Progress { get; set; }
}
