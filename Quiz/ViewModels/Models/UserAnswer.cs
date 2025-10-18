using SQLite;

namespace Quiz.ViewModels.Models;

public class UserAnswer
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    public int QuestionId { get; set; }
    public string SelectedAnswer { get; set; }
    public DateTime TestDate { get; set; }
    public bool IsCorrect { get; set; }
}