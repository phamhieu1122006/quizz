using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using quizz.Data;
using quizz.Models;

namespace quizz.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class QuestionsController : Controller
{
    private readonly ApplicationDbContext _context;

    public QuestionsController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(int? deckId)
    {
        var query = _context.Questions
            .Include(q => q.Deck)
            .Include(q => q.Options.OrderBy(o => o.OrderIndex))
            .AsQueryable();

        if (deckId.HasValue)
            query = query.Where(q => q.DeckId == deckId.Value);

        ViewBag.Decks = await _context.Decks.OrderBy(d => d.Title).ToListAsync();
        ViewBag.SelectedDeckId = deckId;
        return View(await query.OrderByDescending(q => q.Id).ToListAsync());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        int deckId, string content, string? explanation, DifficultyLevel difficulty,
        string optionA, string optionB, string optionC, string optionD, int correctIndex)
    {
        if (string.IsNullOrWhiteSpace(content) || string.IsNullOrWhiteSpace(optionA) || string.IsNullOrWhiteSpace(optionB))
        {
            TempData["Error"] = "Vui lòng nhập nội dung câu hỏi và ít nhất 2 đáp án.";
            return RedirectToAction(nameof(Index), new { deckId });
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
        TempData["Success"] = "Đã thêm câu hỏi và đáp án.";
        return RedirectToAction(nameof(Index), new { deckId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, int? deckId)
    {
        var q = await _context.Questions.FindAsync(id);
        if (q != null)
        {
            var relatedReports = await _context.ErrorReports.Where(r => r.QuestionId == id).ToListAsync();
            foreach (var r in relatedReports) r.QuestionId = null;

            if (await _context.ExamAttemptAnswers.AnyAsync(a => a.QuestionId == id))
            {
                TempData["Error"] = "Câu hỏi đã xuất hiện trong bài thi của học sinh nên không thể xóa.";
                return RedirectToAction(nameof(Index), new { deckId });
            }

            _context.Questions.Remove(q);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Đã xóa câu hỏi.";
        }
        return RedirectToAction(nameof(Index), new { deckId });
    }
}
