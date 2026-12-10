using quizz.Data;
using quizz.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace quizz.Controllers;

[Authorize(Roles = "Student,Teacher,Admin")]
public class StudentController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public StudentController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        var memberships = await _context.ClassMembers
            .Where(m => m.StudentId == user.Id)
            .Select(m => m.ClassroomId)
            .ToListAsync();

        var assignments = await _context.ClassAssignments
            .Include(a => a.Classroom)
            .Include(a => a.Deck).ThenInclude(d => d!.Topic)
            .Include(a => a.Deck).ThenInclude(d => d!.Questions)
            .Where(a => memberships.Contains(a.ClassroomId))
            .OrderBy(a => a.DueDate)
            .ToListAsync();

        var attempts = await _context.ExamAttempts
            .Include(a => a.Deck)
            .Where(a => a.StudentId == user.Id && a.IsCompleted)
            .OrderByDescending(a => a.SubmittedAt)
            .ToListAsync();

        var badges = await _context.UserBadges
            .Include(ub => ub.Badge)
            .Where(ub => ub.UserId == user.Id)
            .OrderByDescending(ub => ub.EarnedAt)
            .ToListAsync();

        ViewBag.User = user;
        ViewBag.CompletedCount = attempts.Count;
        ViewBag.AverageScore = attempts.Any() ? Math.Round(attempts.Average(a => a.Score), 1) : 0;
        ViewBag.Assignments = assignments;
        ViewBag.RecentAttempts = attempts.Take(6).ToList();
        ViewBag.UserBadges = badges;

        return View();
    }

    // ===== LỚP HỌC CỦA TÔI & THAM GIA LỚP =====
    public async Task<IActionResult> Classes()
    {
        var userId = _userManager.GetUserId(User)!;
        var myClasses = await _context.ClassMembers
            .Include(m => m.Classroom).ThenInclude(c => c!.Teacher)
            .Include(m => m.Classroom).ThenInclude(c => c!.Assignments).ThenInclude(a => a.Deck).ThenInclude(d => d!.Questions)
            .Where(m => m.StudentId == userId)
            .OrderByDescending(m => m.JoinedAt)
            .ToListAsync();

        return View(myClasses);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> JoinClass(string joinCode)
    {
        if (string.IsNullOrWhiteSpace(joinCode))
        {
            TempData["Error"] = "Vui lòng nhập mã lớp học.";
            return RedirectToAction(nameof(Classes));
        }

        var code = joinCode.Trim().ToUpperInvariant();
        var classroom = await _context.Classrooms.FirstOrDefaultAsync(c => c.JoinCode == code);
        if (classroom == null)
        {
            TempData["Error"] = $"Không tìm thấy lớp học với mã {code}.";
            return RedirectToAction(nameof(Classes));
        }

        var userId = _userManager.GetUserId(User)!;
        var alreadyJoined = await _context.ClassMembers.AnyAsync(m => m.ClassroomId == classroom.Id && m.StudentId == userId);
        if (alreadyJoined)
        {
            TempData["Error"] = $"Bạn đã tham gia lớp {classroom.Name} rồi.";
            return RedirectToAction(nameof(Classes));
        }

        _context.ClassMembers.Add(new ClassMember
        {
            ClassroomId = classroom.Id,
            StudentId = userId
        });
        await _context.SaveChangesAsync();
        TempData["Success"] = $"Đã tham gia lớp {classroom.Name} thành công!";
        return RedirectToAction(nameof(Classes));
    }

    // ===== DANH SÁCH BỘ ĐỀ CÔNG KHAI =====
    public async Task<IActionResult> Decks(string? topic)
    {
        var query = _context.Decks
            .Include(d => d.Topic)
            .Include(d => d.CreatedBy)
            .Include(d => d.Questions)
            .Where(d => d.Status == DeckStatus.Approved && d.IsPublic);

        if (!string.IsNullOrWhiteSpace(topic))
        {
            query = query.Where(d => d.Topic != null && d.Topic.Slug == topic);
        }

        ViewBag.Topics = await _context.Topics.OrderBy(t => t.Name).ToListAsync();
        ViewBag.SelectedTopic = topic;
        return View(await query.OrderByDescending(d => d.CreatedAt).ToListAsync());
    }

    // ===== LUYỆN TẬP THẺ GHI NHỚ (FLASHCARD) =====
    public async Task<IActionResult> Practice(int id)
    {
        var deck = await _context.Decks
            .Include(d => d.Topic)
            .Include(d => d.Questions.OrderBy(q => q.OrderIndex))
            .ThenInclude(q => q.Options.OrderBy(o => o.OrderIndex))
            .FirstOrDefaultAsync(d => d.Id == id);

        if (deck == null || !deck.Questions.Any())
        {
            TempData["Error"] = "Bộ đề chưa có câu hỏi để luyện tập.";
            return RedirectToAction(nameof(Decks));
        }

        return View(deck);
    }

    // ===== LÀM BÀI THI TRẮC NGHIỆM =====
    [HttpGet]
    public async Task<IActionResult> Exam(int id, int? classroomId = null)
    {
        var deck = await _context.Decks
            .Include(d => d.Questions.OrderBy(q => q.OrderIndex))
            .ThenInclude(q => q.Options.OrderBy(o => o.OrderIndex))
            .FirstOrDefaultAsync(d => d.Id == id);

        if (deck == null || !deck.Questions.Any())
        {
            TempData["Error"] = "Bộ đề chưa có câu hỏi để thi.";
            return RedirectToAction(nameof(Decks));
        }

        var userId = _userManager.GetUserId(User)!;
        var attempt = await _context.ExamAttempts
            .FirstOrDefaultAsync(a => a.DeckId == id && a.StudentId == userId && !a.IsCompleted && a.EndsAt > DateTime.UtcNow);

        if (attempt == null)
        {
            attempt = new ExamAttempt
            {
                DeckId = id,
                StudentId = userId,
                ClassroomId = classroomId,
                StartedAt = DateTime.UtcNow,
                EndsAt = DateTime.UtcNow.AddMinutes(deck.DurationMinutes),
                TotalQuestions = deck.Questions.Count,
                Mode = "Exam"
            };
            _context.ExamAttempts.Add(attempt);
            await _context.SaveChangesAsync();
        }

        ViewBag.Attempt = attempt;
        return View(deck);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitExam(int attemptId, Dictionary<int, int>? answers)
    {
        answers ??= new Dictionary<int, int>();
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        var attempt = await _context.ExamAttempts
            .Include(a => a.Deck)
            .ThenInclude(d => d!.Questions)
            .ThenInclude(q => q.Options)
            .FirstOrDefaultAsync(a => a.Id == attemptId && a.StudentId == user.Id);

        if (attempt == null) return NotFound();
        if (attempt.IsCompleted)
        {
            return RedirectToAction(nameof(ExamResult), new { id = attempt.Id });
        }

        var questions = attempt.Deck!.Questions.ToList();
        int correctCount = 0;

        foreach (var q in questions)
        {
            answers.TryGetValue(q.Id, out int selectedOptionId);
            var selectedOption = q.Options.FirstOrDefault(o => o.Id == selectedOptionId);
            bool isCorrect = selectedOption?.IsCorrect == true;
            if (isCorrect) correctCount++;

            _context.ExamAttemptAnswers.Add(new ExamAttemptAnswer
            {
                ExamAttemptId = attempt.Id,
                QuestionId = q.Id,
                SelectedOptionId = selectedOption?.Id,
                IsCorrect = isCorrect
            });
        }

        int total = questions.Count;
        double score = total > 0 ? Math.Round((double)correctCount / total * 10.0, 1) : 0;
        int earnedXp = 10 + (correctCount * 10);

        attempt.CorrectCount = correctCount;
        attempt.TotalQuestions = total;
        attempt.Score = score;
        attempt.EarnedXp = earnedXp;
        attempt.SubmittedAt = DateTime.UtcNow;
        attempt.IsCompleted = true;

        // Cập nhật XP và Streak
        var today = DateTime.UtcNow.Date;
        if (user.LastStudyDate?.Date == today.AddDays(-1))
        {
            user.StreakDays += 1;
        }
        else if (user.LastStudyDate?.Date != today)
        {
            user.StreakDays = Math.Max(1, user.StreakDays);
        }
        user.LastStudyDate = DateTime.UtcNow;
        user.XP += earnedXp;
        await _userManager.UpdateAsync(user);

        // Kiểm tra mở khóa huy hiệu mới
        var eligibleBadges = await _context.Badges
            .Where(b => b.RequiredXp <= user.XP)
            .ToListAsync();
        var ownedBadgeIds = await _context.UserBadges
            .Where(ub => ub.UserId == user.Id)
            .Select(ub => ub.BadgeId)
            .ToListAsync();

        foreach (var badge in eligibleBadges.Where(b => !ownedBadgeIds.Contains(b.Id)))
        {
            _context.UserBadges.Add(new UserBadge
            {
                UserId = user.Id,
                BadgeId = badge.Id
            });
        }

        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(ExamResult), new { id = attempt.Id });
    }

    public async Task<IActionResult> ExamResult(int id)
    {
        var userId = _userManager.GetUserId(User)!;
        var attempt = await _context.ExamAttempts
            .Include(a => a.Deck)
            .Include(a => a.Answers).ThenInclude(ans => ans.Question).ThenInclude(q => q!.Options)
            .Include(a => a.Answers).ThenInclude(ans => ans.SelectedOption)
            .FirstOrDefaultAsync(a => a.Id == id && (a.StudentId == userId || User.IsInRole("Admin") || User.IsInRole("Teacher")));

        if (attempt == null) return NotFound();
        return View(attempt);
    }

    // ===== LỊCH SỬ, XP & HUY HIỆU =====
    public async Task<IActionResult> History()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        var attempts = await _context.ExamAttempts
            .Include(a => a.Deck).ThenInclude(d => d!.Topic)
            .Where(a => a.StudentId == user.Id && a.IsCompleted)
            .OrderByDescending(a => a.SubmittedAt)
            .ToListAsync();

        var allBadges = await _context.Badges.OrderBy(b => b.RequiredXp).ToListAsync();
        var earnedBadgeIds = await _context.UserBadges
            .Where(ub => ub.UserId == user.Id)
            .Select(ub => ub.BadgeId)
            .ToListAsync();

        ViewBag.User = user;
        ViewBag.AllBadges = allBadges;
        ViewBag.EarnedBadgeIds = earnedBadgeIds;

        return View(attempts);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReportError(int? deckId, int? questionId, string title, string description)
    {
        if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(description))
        {
            TempData["Error"] = "Vui lòng nhập tiêu đề và mô tả lỗi.";
            return RedirectToAction(nameof(Decks));
        }

        var userId = _userManager.GetUserId(User)!;
        _context.ErrorReports.Add(new ErrorReport
        {
            DeckId = deckId,
            QuestionId = questionId,
            ReporterId = userId,
            Title = title.Trim(),
            Description = description.Trim(),
            Status = ReportStatus.Pending
        });
        await _context.SaveChangesAsync();
        TempData["Success"] = "Đã gửi báo lỗi tới quản trị viên. Cảm ơn bạn đã đóng góp!";
        return RedirectToAction(nameof(History));
    }
}

