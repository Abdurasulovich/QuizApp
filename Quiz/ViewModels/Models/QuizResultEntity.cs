using SQLite;

namespace Quiz.ViewModels.Models;
[Table("QuizResults")]
public class QuizResultEntity
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int SubjectId { get; set; }

    public int TotalQuestions { get; set; }

    public int CorrectAnswers { get; set; }

    public int WrongAnswers { get; set; }

    public double Percentage { get; set; }

    public DateTime CompletedAt { get; set; } = DateTime.Now;
}
