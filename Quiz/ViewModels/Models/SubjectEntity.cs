using SQLite;

namespace Quiz.ViewModels.Models;
[Table("Subjects")]
public class SubjectEntity
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [MaxLength(200)]
    public string Name { get; set; }

    [MaxLength(500)]
    public string FileName { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public int TotalQuestions { get; set; }

    public string Image { get; set; }
}
