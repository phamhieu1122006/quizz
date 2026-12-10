using System.ComponentModel.DataAnnotations;

namespace quizz.Models;

public class Classroom
{
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required, MaxLength(12)]
    public string JoinCode { get; set; } = string.Empty;

    [MaxLength(300)]
    public string? Description { get; set; }

    [Required]
    public string TeacherId { get; set; } = string.Empty;
    public ApplicationUser? Teacher { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<ClassMember> Members { get; set; } = new List<ClassMember>();
    public ICollection<ClassAssignment> Assignments { get; set; } = new List<ClassAssignment>();
}

public class ClassMember
{
    public int Id { get; set; }

    public int ClassroomId { get; set; }
    public Classroom? Classroom { get; set; }

    [Required]
    public string StudentId { get; set; } = string.Empty;
    public ApplicationUser? Student { get; set; }

    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
}

public class ClassAssignment
{
    public int Id { get; set; }

    public int ClassroomId { get; set; }
    public Classroom? Classroom { get; set; }

    public int DeckId { get; set; }
    public Deck? Deck { get; set; }

    public DateTime? DueDate { get; set; }

    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;
}

public class ExamAttempt
{
    public int Id { get; set; }

    public int DeckId { get; set; }
    public Deck? Deck { get; set; }

    [Required]
    public string StudentId { get; set; } = string.Empty;
    public ApplicationUser? Student { get; set; }

    public int? ClassroomId { get; set; }
    public Classroom? Classroom { get; set; }

    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime EndsAt { get; set; }
    public DateTime? SubmittedAt { get; set; }

    public double Score { get; set; }
    public int CorrectCount { get; set; }
    public int TotalQuestions { get; set; }
    public int EarnedXp { get; set; }
    public bool IsCompleted { get; set; }

    [MaxLength(20)]
    public string Mode { get; set; } = "Exam";

    public ICollection<ExamAttemptAnswer> Answers { get; set; } = new List<ExamAttemptAnswer>();
}

public class ExamAttemptAnswer
{
    public int Id { get; set; }

    public int ExamAttemptId { get; set; }
    public ExamAttempt? ExamAttempt { get; set; }

    public int QuestionId { get; set; }
    public Question? Question { get; set; }

    public int? SelectedOptionId { get; set; }
    public AnswerOption? SelectedOption { get; set; }

    public bool IsFlagged { get; set; }
    public bool IsCorrect { get; set; }
}

public class Badge
{
    public int Id { get; set; }

    [Required, MaxLength(80)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(250)]
    public string Description { get; set; } = string.Empty;

    [MaxLength(20)]
    public string Icon { get; set; } = "🏅";

    public int RequiredXp { get; set; }

    public ICollection<UserBadge> UserBadges { get; set; } = new List<UserBadge>();
}

public class UserBadge
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    public int BadgeId { get; set; }
    public Badge? Badge { get; set; }

    public DateTime EarnedAt { get; set; } = DateTime.UtcNow;
}

public class ErrorReport
{
    public int Id { get; set; }

    public int? QuestionId { get; set; }
    public Question? Question { get; set; }

    public int? DeckId { get; set; }
    public Deck? Deck { get; set; }

    [Required]
    public string ReporterId { get; set; } = string.Empty;
    public ApplicationUser? Reporter { get; set; }

    [Required, MaxLength(150)]
    public string Title { get; set; } = string.Empty;

    [Required, MaxLength(1000)]
    public string Description { get; set; } = string.Empty;

    public ReportStatus Status { get; set; } = ReportStatus.Pending;

    [MaxLength(500)]
    public string? AdminNote { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ResolvedAt { get; set; }
}

