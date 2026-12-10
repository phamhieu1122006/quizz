using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using quizz.Data;
using quizz.Models;

namespace quizz.ViewComponents;

public class FeaturedDecksViewComponent : ViewComponent
{
    private readonly ApplicationDbContext _context;

    public FeaturedDecksViewComponent(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IViewComponentResult> InvokeAsync(int count = 6)
    {
        var decks = await _context.Decks
            .Include(d => d.Topic)
            .Include(d => d.CreatedBy)
            .Include(d => d.Questions)
            .Where(d => d.Status == DeckStatus.Approved && d.IsPublic)
            .OrderByDescending(d => d.CreatedAt)
            .Take(count)
            .ToListAsync();

        return View(decks);
    }
}
