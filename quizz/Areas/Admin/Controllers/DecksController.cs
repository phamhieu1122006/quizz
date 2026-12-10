using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using quizz.Data;
using quizz.Models;

namespace quizz.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class DecksController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public DecksController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var decks = await _context.Decks
            .Include(d => d.Topic)
            .Include(d => d.CreatedBy)
            .Include(d => d.Questions)
            .OrderByDescending(d => d.CreatedAt)
            .ToListAsync();
        ViewBag.Topics = await _context.Topics.OrderBy(t => t.Name).ToListAsync();
        return View(decks);
    }

    public async Task<IActionResult> Pending()
    {
        var pending = await _context.Decks
            .Include(d => d.Topic)
            .Include(d => d.CreatedBy)
            .Include(d => d.Questions)
            .Where(d => d.Status == DeckStatus.PendingApproval)
            .OrderByDescending(d => d.CreatedAt)
            .ToListAsync();
        return View(pending);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string title, int topicId, int durationMinutes, string? description, string badgeText = "Q", string colorClass = "c1")
    {
        var userId = _userManager.GetUserId(User)!;
        if (string.IsNullOrWhiteSpace(title))
        {
            TempData["Error"] = "Tên bộ đề không được để trống.";
            return RedirectToAction(nameof(Index));
        }

        _context.Decks.Add(new Deck
        {
            Title = title.Trim(),
            Description = description?.Trim(),
            TopicId = topicId,
            CreatedById = userId,
            DurationMinutes = Math.Clamp(durationMinutes, 5, 180),
            Status = DeckStatus.Approved,
            IsPublic = true,
            BadgeText = string.IsNullOrWhiteSpace(badgeText) ? "Q" : badgeText.Trim(),
            ColorClass = string.IsNullOrWhiteSpace(colorClass) ? "c1" : colorClass.Trim()
        });
        await _context.SaveChangesAsync();
        TempData["Success"] = "Đã tạo bộ đề mới.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        var deck = await _context.Decks.FindAsync(id);
        if (deck != null)
        {
            deck.Status = DeckStatus.Approved;
            await _context.SaveChangesAsync();
            TempData["Success"] = $"Đã duyệt bộ đề \"{deck.Title}\".";
        }
        return RedirectToAction(nameof(Pending));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id)
    {
        var deck = await _context.Decks.FindAsync(id);
        if (deck != null)
        {
            deck.Status = DeckStatus.Rejected;
            await _context.SaveChangesAsync();
            TempData["Success"] = $"Đã từ chối bộ đề \"{deck.Title}\".";
        }
        return RedirectToAction(nameof(Pending));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var deck = await _context.Decks.FindAsync(id);
        if (deck != null)
        {
            var reports = await _context.ErrorReports.Where(r => r.DeckId == id).ToListAsync();
            foreach (var r in reports) r.DeckId = null;

            if (await _context.ExamAttempts.AnyAsync(a => a.DeckId == id))
            {
                deck.Status = DeckStatus.Closed;
                deck.IsPublic = false;
                await _context.SaveChangesAsync();
                TempData["Success"] = "Bộ đề đã có lượt làm bài nên được chuyển sang trạng thái Đã đóng.";
                return RedirectToAction(nameof(Index));
            }

            _context.Decks.Remove(deck);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Đã xóa bộ đề.";
        }
        return RedirectToAction(nameof(Index));
    }
}
