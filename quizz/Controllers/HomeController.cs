using System.Diagnostics;
using quizz.Data;
using quizz.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace quizz.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;

    public HomeController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var topics = await _context.Topics
            .OrderBy(t => t.Name)
            .ToListAsync();

        var decks = await _context.Decks
            .Include(d => d.Topic)
            .Include(d => d.CreatedBy)
            .Include(d => d.Questions)
            .Where(d => d.Status == DeckStatus.Approved && d.IsPublic)
            .OrderByDescending(d => d.CreatedAt)
            .Take(9)
            .ToListAsync();

        ViewBag.Topics = topics;
        ViewBag.TotalDecks = await _context.Decks.CountAsync(d => d.Status == DeckStatus.Approved);
        ViewBag.TotalUsers = await _context.Users.CountAsync();
        ViewBag.TotalQuestions = await _context.Questions.CountAsync();

        return View(decks);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}

