using SQLite;
namespace Quiz.ViewModels.Models;
[Table("Questions")]
public class QuestionEntity
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int SubjectId { get; set; }

    [MaxLength(1000)]
    public string Text { get; set; }

    [MaxLength(500)]
    public string OptionA { get; set; }

    [MaxLength(500)]
    public string OptionB { get; set; }

    [MaxLength(500)]
    public string OptionC { get; set; }

    [MaxLength(500)]
    public string OptionD { get; set; }

    [MaxLength(500)]
    public string CorrectAnswer { get; set; }

    public int OrderIndex { get; set; }
}
