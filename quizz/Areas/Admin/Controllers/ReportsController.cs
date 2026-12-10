using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using quizz.Data;
using quizz.Models;

namespace quizz.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class ReportsController : Controller
{
    private readonly ApplicationDbContext _context;

    public ReportsController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var reports = await _context.ErrorReports
            .Include(r => r.Reporter)
            .Include(r => r.Deck)
            .Include(r => r.Question)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();
        return View(reports);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Resolve(int id, string? adminNote, bool ignore = false)
    {
        var report = await _context.ErrorReports.FindAsync(id);
        if (report != null)
        {
            report.Status = ignore ? ReportStatus.Ignored : ReportStatus.Resolved;
            report.AdminNote = adminNote?.Trim();
            report.ResolvedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            TempData["Success"] = ignore ? "Đã bỏ qua báo lỗi." : "Đã xử lý báo lỗi.";
        }
        return RedirectToAction(nameof(Index));
    }
}
