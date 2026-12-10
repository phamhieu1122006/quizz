using System.ComponentModel.DataAnnotations;

namespace quizz.Models;

public enum DeckStatus
{
    Draft = 0,
    PendingApproval = 1,
    Approved = 2,
    Rejected = 3,
    Closed = 4
}

public enum DifficultyLevel
{
    Easy = 0,
    Medium = 1,
    Hard = 2
}

public enum ReportStatus
{
    Pending = 0,
    Resolved = 1,
    Ignored = 2
}

public class Topic
{
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string Slug { get; set; } = string.Empty;

    [MaxLength(300)]
    public string? Description { get; set; }

    [MaxLength(20)]
    public string Icon { get; set; } = "📚";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Deck> Decks { get; set; } = new List<Deck>();
}

public class Deck
{
    public int Id { get; set; }

    [Required, MaxLength(150)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    public int TopicId { get; set; }
    public Topic? Topic { get; set; }

    [Required]
    public string CreatedById { get; set; } = string.Empty;
    public ApplicationUser? CreatedBy { get; set; }

    public int DurationMinutes { get; set; } = 30;

    public DeckStatus Status { get; set; } = DeckStatus.PendingApproval;

    public bool IsPublic { get; set; } = true;

    public bool ShuffleQuestions { get; set; } = true;

    [MaxLength(10)]
    public string ColorClass { get; set; } = "c1";

    [MaxLength(10)]
    public string BadgeText { get; set; } = "Aa";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Question> Questions { get; set; } = new List<Question>();
    public ICollection<ClassAssignment> ClassAssignments { get; set; } = new List<ClassAssignment>();
    public ICollection<ExamAttempt> ExamAttempts { get; set; } = new List<ExamAttempt>();
}

public class Question
{
    public int Id { get; set; }

    public int DeckId { get; set; }
    public Deck? Deck { get; set; }

    [Required, MaxLength(1000)]
    public string Content { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Explanation { get; set; }

    public DifficultyLevel Difficulty { get; set; } = DifficultyLevel.Easy;

    public int OrderIndex { get; set; }

    public ICollection<AnswerOption> Options { get; set; } = new List<AnswerOption>();
}

public class AnswerOption
{
    public int Id { get; set; }

    public int QuestionId { get; set; }
    public Question? Question { get; set; }

    [Required, MaxLength(500)]
    public string Text { get; set; } = string.Empty;

    public bool IsCorrect { get; set; }

    public int OrderIndex { get; set; }
}

