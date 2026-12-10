using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace quizz.Models;

public class ApplicationUser : IdentityUser
{
    [Required, MaxLength(120)]
    public string FullName { get; set; } = string.Empty;

    public bool IsApproved { get; set; } = true;

    public int XP { get; set; } = 0;

    public int StreakDays { get; set; } = 0;

    public DateTime? LastStudyDate { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Deck> CreatedDecks { get; set; } = new List<Deck>();
    public ICollection<Classroom> TeachingClasses { get; set; } = new List<Classroom>();
    public ICollection<ClassMember> ClassMemberships { get; set; } = new List<ClassMember>();
    public ICollection<ExamAttempt> ExamAttempts { get; set; } = new List<ExamAttempt>();
    public ICollection<UserBadge> UserBadges { get; set; } = new List<UserBadge>();
    public ICollection<ErrorReport> ErrorReports { get; set; } = new List<ErrorReport>();
}

