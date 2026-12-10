using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using quizz.Data;
using quizz.Models;

namespace quizz.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;

    public HomeController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.TotalUsers = await _context.Users.CountAsync();
        ViewBag.TotalDecks = await _context.Decks.CountAsync();
        ViewBag.TotalQuestions = await _context.Questions.CountAsync();
        ViewBag.TotalClassrooms = await _context.Classrooms.CountAsync();
        ViewBag.PendingDecks = await _context.Decks.CountAsync(d => d.Status == DeckStatus.PendingApproval);
        ViewBag.PendingUsers = await _context.Users.CountAsync(u => !u.IsApproved);
        ViewBag.PendingReports = await _context.ErrorReports.CountAsync(r => r.Status == ReportStatus.Pending);

        ViewBag.RecentDecks = await _context.Decks
            .Include(d => d.CreatedBy)
            .Include(d => d.Topic)
            .OrderByDescending(d => d.CreatedAt)
            .Take(5)
            .ToListAsync();

        ViewBag.RecentReports = await _context.ErrorReports
            .Include(r => r.Reporter)
            .OrderByDescending(r => r.CreatedAt)
            .Take(5)
            .ToListAsync();

        return View();
    }
}
