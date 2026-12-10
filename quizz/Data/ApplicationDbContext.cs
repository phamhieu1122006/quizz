using quizz.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace quizz.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Topic> Topics => Set<Topic>();
    public DbSet<Deck> Decks => Set<Deck>();
    public DbSet<Question> Questions => Set<Question>();
    public DbSet<AnswerOption> AnswerOptions => Set<AnswerOption>();
    public DbSet<Classroom> Classrooms => Set<Classroom>();
    public DbSet<ClassMember> ClassMembers => Set<ClassMember>();
    public DbSet<ClassAssignment> ClassAssignments => Set<ClassAssignment>();
    public DbSet<ExamAttempt> ExamAttempts => Set<ExamAttempt>();
    public DbSet<ExamAttemptAnswer> ExamAttemptAnswers => Set<ExamAttemptAnswer>();
    public DbSet<Badge> Badges => Set<Badge>();
    public DbSet<UserBadge> UserBadges => Set<UserBadge>();
    public DbSet<ErrorReport> ErrorReports => Set<ErrorReport>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Topic>()
            .HasIndex(t => t.Slug)
            .IsUnique();

        builder.Entity<Classroom>()
            .HasIndex(c => c.JoinCode)
            .IsUnique();

        builder.Entity<ClassMember>()
            .HasIndex(m => new { m.ClassroomId, m.StudentId })
            .IsUnique();

        builder.Entity<UserBadge>()
            .HasIndex(ub => new { ub.UserId, ub.BadgeId })
            .IsUnique();

        builder.Entity<Deck>()
            .HasOne(d => d.Topic)
            .WithMany(t => t.Decks)
            .HasForeignKey(d => d.TopicId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Deck>()
            .HasOne(d => d.CreatedBy)
            .WithMany(u => u.CreatedDecks)
            .HasForeignKey(d => d.CreatedById)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Question>()
            .HasOne(q => q.Deck)
            .WithMany(d => d.Questions)
            .HasForeignKey(q => q.DeckId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<AnswerOption>()
            .HasOne(o => o.Question)
            .WithMany(q => q.Options)
            .HasForeignKey(o => o.QuestionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Classroom>()
            .HasOne(c => c.Teacher)
            .WithMany(u => u.TeachingClasses)
            .HasForeignKey(c => c.TeacherId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<ClassMember>()
            .HasOne(m => m.Classroom)
            .WithMany(c => c.Members)
            .HasForeignKey(m => m.ClassroomId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<ClassMember>()
            .HasOne(m => m.Student)
            .WithMany(u => u.ClassMemberships)
            .HasForeignKey(m => m.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<ClassAssignment>()
            .HasOne(a => a.Classroom)
            .WithMany(c => c.Assignments)
            .HasForeignKey(a => a.ClassroomId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<ClassAssignment>()
            .HasOne(a => a.Deck)
            .WithMany(d => d.ClassAssignments)
            .HasForeignKey(a => a.DeckId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<ExamAttempt>()
            .HasOne(e => e.Deck)
            .WithMany(d => d.ExamAttempts)
            .HasForeignKey(e => e.DeckId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<ExamAttempt>()
            .HasOne(e => e.Student)
            .WithMany(u => u.ExamAttempts)
            .HasForeignKey(e => e.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<ExamAttempt>()
            .HasOne(e => e.Classroom)
            .WithMany()
            .HasForeignKey(e => e.ClassroomId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<ExamAttemptAnswer>()
            .HasOne(a => a.ExamAttempt)
            .WithMany(e => e.Answers)
            .HasForeignKey(a => a.ExamAttemptId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<ExamAttemptAnswer>()
            .HasOne(a => a.Question)
            .WithMany()
            .HasForeignKey(a => a.QuestionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<ExamAttemptAnswer>()
            .HasOne(a => a.SelectedOption)
            .WithMany()
            .HasForeignKey(a => a.SelectedOptionId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.Entity<UserBadge>()
            .HasOne(ub => ub.User)
            .WithMany(u => u.UserBadges)
            .HasForeignKey(ub => ub.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<UserBadge>()
            .HasOne(ub => ub.Badge)
            .WithMany(b => b.UserBadges)
            .HasForeignKey(ub => ub.BadgeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<ErrorReport>()
            .HasOne(r => r.Reporter)
            .WithMany(u => u.ErrorReports)
            .HasForeignKey(r => r.ReporterId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<ErrorReport>()
            .HasOne(r => r.Question)
            .WithMany()
            .HasForeignKey(r => r.QuestionId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.Entity<ErrorReport>()
            .HasOne(r => r.Deck)
            .WithMany()
            .HasForeignKey(r => r.DeckId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}

