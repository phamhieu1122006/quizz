using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using quizz.Data;
using quizz.Models;
using quizz.Utilities;

namespace quizz.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class TopicsController : Controller
{
    private readonly ApplicationDbContext _context;

    public TopicsController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var topics = await _context.Topics.Include(t => t.Decks).OrderBy(t => t.Name).ToListAsync();
        return View(topics);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string name, string? slug, string? description, string icon = "📚")
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            TempData["Error"] = "Tên chủ đề không được để trống.";
            return RedirectToAction(nameof(Index));
        }

        var normalizedSlug = string.IsNullOrWhiteSpace(slug)
            ? Function.TitleSlugGenerationAlias(name)
            : Function.TitleSlugGenerationAlias(slug);

        if (await _context.Topics.AnyAsync(t => t.Slug == normalizedSlug))
        {
            TempData["Error"] = "Slug chủ đề đã tồn tại.";
            return RedirectToAction(nameof(Index));
        }

        _context.Topics.Add(new Topic
        {
            Name = name.Trim(),
            Slug = normalizedSlug,
            Description = description?.Trim(),
            Icon = string.IsNullOrWhiteSpace(icon) ? "📚" : icon.Trim()
        });
        await _context.SaveChangesAsync();
        TempData["Success"] = "Đã thêm chủ đề mới.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var topic = await _context.Topics.Include(t => t.Decks).FirstOrDefaultAsync(t => t.Id == id);
        if (topic == null) return RedirectToAction(nameof(Index));
        if (topic.Decks.Any())
        {
            TempData["Error"] = "Không thể xóa chủ đề đang có bộ đề.";
            return RedirectToAction(nameof(Index));
        }
        _context.Topics.Remove(topic);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Đã xóa chủ đề.";
        return RedirectToAction(nameof(Index));
    }
}
