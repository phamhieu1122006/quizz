using quizz.Data;
using quizz.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace quizz.Controllers;

[Authorize(Roles = "Teacher,Admin")]
public class TeacherController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public TeacherController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var userId = _userManager.GetUserId(User)!;
        var myClasses = await _context.Classrooms
            .Include(c => c.Members)
            .Include(c => c.Assignments)
            .Where(c => c.TeacherId == userId)
            .ToListAsync();

        var myDecks = await _context.Decks
            .Include(d => d.Questions)
            .Where(d => d.CreatedById == userId)
            .OrderByDescending(d => d.CreatedAt)
            .ToListAsync();

        var myDeckIds = myDecks.Select(d => d.Id).ToList();
        var recentAttempts = await _context.ExamAttempts
            .Include(a => a.Student)
            .Include(a => a.Deck)
            .Where(a => myDeckIds.Contains(a.DeckId) && a.IsCompleted)
            .OrderByDescending(a => a.SubmittedAt)
            .Take(6)
            .ToListAsync();

        ViewBag.ClassCount = myClasses.Count;
        ViewBag.StudentCount = myClasses.SelectMany(c => c.Members).Select(m => m.StudentId).Distinct().Count();
        ViewBag.DeckCount = myDecks.Count;
        ViewBag.QuestionCount = myDecks.Sum(d => d.Questions.Count);
        ViewBag.RecentDecks = myDecks.Take(5).ToList();
        ViewBag.RecentAttempts = recentAttempts;

        return View();
    }

    // ===== QUẢN LÝ LỚP HỌC =====
    public async Task<IActionResult> Classes()
    {
        var userId = _userManager.GetUserId(User)!;
        var classes = await _context.Classrooms
            .Include(c => c.Members)
            .Include(c => c.Assignments)
            .Where(c => c.TeacherId == userId)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();
        return View(classes);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateClass(string name, string? description)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            TempData["Error"] = "Tên lớp học không được để trống.";
            return RedirectToAction(nameof(Classes));
        }

        var userId = _userManager.GetUserId(User)!;
        var joinCode = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();

        _context.Classrooms.Add(new Classroom
        {
            Name = name.Trim(),
            Description = description?.Trim(),
            JoinCode = joinCode,
            TeacherId = userId
        });
        await _context.SaveChangesAsync();
        TempData["Success"] = $"Đã tạo lớp {name.Trim()} với mã tham gia {joinCode}.";
        return RedirectToAction(nameof(Classes));
    }

    public async Task<IActionResult> ClassDetails(int id)
    {
        var userId = _userManager.GetUserId(User)!;
        var classroom = await _context.Classrooms
            .Include(c => c.Members).ThenInclude(m => m.Student)
            .Include(c => c.Assignments).ThenInclude(a => a.Deck).ThenInclude(d => d!.Questions)
            .FirstOrDefaultAsync(c => c.Id == id && (c.TeacherId == userId || User.IsInRole("Admin")));

        if (classroom == null) return NotFound();

        ViewBag.AvailableDecks = await _context.Decks
            .Where(d => d.CreatedById == userId || d.Status == DeckStatus.Approved)
            .OrderBy(d => d.Title)
            .ToListAsync();

        return View(classroom);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignDeckToClass(int classroomId, int deckId, DateTime? dueDate)
    {
        var exists = await _context.ClassAssignments.AnyAsync(a => a.ClassroomId == classroomId && a.DeckId == deckId);
        if (!exists)
        {
            _context.ClassAssignments.Add(new ClassAssignment
            {
                ClassroomId = classroomId,
                DeckId = deckId,
                DueDate = dueDate
            });
            await _context.SaveChangesAsync();
            TempData["Success"] = "Đã giao bộ đề cho lớp.";
        }
        else
        {
            TempData["Error"] = "Bộ đề này đã được giao cho lớp trước đó.";
        }
        return RedirectToAction(nameof(ClassDetails), new { id = classroomId });
    }

    // ===== QUẢN LÝ BỘ ĐỀ & CÂU HỎI =====
    public async Task<IActionResult> Decks()
    {
        var userId = _userManager.GetUserId(User)!;
        var decks = await _context.Decks
            .Include(d => d.Topic)
            .Include(d => d.Questions)
            .Where(d => d.CreatedById == userId)
            .OrderByDescending(d => d.CreatedAt)
            .ToListAsync();

        ViewBag.Topics = await _context.Topics.OrderBy(t => t.Name).ToListAsync();
        ViewBag.Classes = await _context.Classrooms.Where(c => c.TeacherId == userId).OrderBy(c => c.Name).ToListAsync();
        return View(decks);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateDeck(string title, int topicId, int durationMinutes, string? description, bool isPublic = true)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            TempData["Error"] = "Tên bộ đề không được để trống.";
            return RedirectToAction(nameof(Decks));
        }

        var userId = _userManager.GetUserId(User)!;
        var deck = new Deck
        {
            Title = title.Trim(),
            Description = description?.Trim(),
            TopicId = topicId,
            CreatedById = userId,
            DurationMinutes = Math.Clamp(durationMinutes, 5, 180),
            Status = DeckStatus.PendingApproval,
            IsPublic = isPublic,
            BadgeText = title.Trim()[..Math.Min(2, title.Trim().Length)].ToUpperInvariant(),
            ColorClass = "c1"
        };

        _context.Decks.Add(deck);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Đã tạo bộ đề (chờ Admin duyệt công khai, bạn vẫn có thể thêm câu hỏi và giao cho lớp).";
        return RedirectToAction(nameof(EditDeck), new { id = deck.Id });
    }

    public async Task<IActionResult> EditDeck(int id)
    {
        var userId = _userManager.GetUserId(User)!;
        var deck = await _context.Decks
            .Include(d => d.Topic)
            .Include(d => d.Questions.OrderBy(q => q.OrderIndex))
            .ThenInclude(q => q.Options.OrderBy(o => o.OrderIndex))
            .FirstOrDefaultAsync(d => d.Id == id && (d.CreatedById == userId || User.IsInRole("Admin")));

        if (deck == null) return NotFound();
        return View(deck);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddQuestion(
        int deckId,
        string content,
        string? explanation,
        DifficultyLevel difficulty,
        string optionA,
        string optionB,
        string optionC,
        string optionD,
        int correctIndex)
    {
        if (string.IsNullOrWhiteSpace(content) || string.IsNullOrWhiteSpace(optionA) || string.IsNullOrWhiteSpace(optionB))
        {
            TempData["Error"] = "Vui lòng nhập nội dung câu hỏi và ít nhất 2 đáp án.";
            return RedirectToAction(nameof(EditDeck), new { id = deckId });
        }

        var nextOrder = await _context.Questions.CountAsync(q => q.DeckId == deckId) + 1;
        var question = new Question
        {
            DeckId = deckId,
            Content = content.Trim(),
            Explanation = explanation?.Trim(),
            Difficulty = difficulty,
            OrderIndex = nextOrder
        };

        var texts = new[] { optionA, optionB, optionC, optionD };
        for (int i = 0; i < texts.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(texts[i])) continue;
            question.Options.Add(new AnswerOption
            {
                Text = texts[i].Trim(),
                IsCorrect = (i + 1) == correctIndex,
                OrderIndex = i + 1
            });
        }

        _context.Questions.Add(question);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Đã thêm câu hỏi vào bộ đề.";
        return RedirectToAction(nameof(EditDeck), new { id = deckId });
    }

    // ===== KẾT QUẢ HỌC SINH =====
    public async Task<IActionResult> Results()
    {
        var userId = _userManager.GetUserId(User)!;
        var myDeckIds = await _context.Decks
            .Where(d => d.CreatedById == userId)
            .Select(d => d.Id)
            .ToListAsync();

        var attempts = await _context.ExamAttempts
            .Include(a => a.Student)
            .Include(a => a.Deck)
            .Include(a => a.Classroom)
            .Where(a => myDeckIds.Contains(a.DeckId) && a.IsCompleted)
            .OrderByDescending(a => a.SubmittedAt)
            .ToListAsync();

        return View(attempts);
    }
}

