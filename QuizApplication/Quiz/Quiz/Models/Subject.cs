using System.ComponentModel.DataAnnotations;

namespace Quiz.Models;

/// <summary>One test file from Google Drive (one .docx = one subject).</summary>
public class Subject
{
    [Key]
    public int Id { get; set; }

    [Required]
    public string Title { get; set; } = string.Empty;

    /// <summary>Google Drive file id.</summary>
    [Required]
    public string SourceId { get; set; } = string.Empty;

    /// <summary>md5 or modified time of the Drive file; a change means re-download.</summary>
    public string Version { get; set; } = string.Empty;

    public int QuestionCount { get; set; }

    public DateTime SyncedAt { get; set; }

    public List<Question> Questions { get; set; } = new();
}
