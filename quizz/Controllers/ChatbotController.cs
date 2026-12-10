using quizz.Data;
using quizz.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace quizz.Controllers;

public class ChatbotController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public ChatbotController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public record ChatRequest(string Message);

    [HttpPost]
    public async Task<IActionResult> Ask([FromBody] ChatRequest req)
    {
        var msg = (req?.Message ?? string.Empty).Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(msg))
        {
            return Json(new { reply = "Bạn hãy nhập câu hỏi để Họt Bot hỗ trợ nhé!" });
        }

        if (msg.Contains("bộ thẻ") || msg.Contains("đề thi") || msg.Contains("gợi ý"))
        {
            var topDecks = await _context.Decks
                .Where(d => d.Status == DeckStatus.Approved && d.IsPublic)
                .OrderByDescending(d => d.CreatedAt)
                .Take(3)
                .Select(d => d.Title)
                .ToListAsync();

            var list = topDecks.Any() ? string.Join(", ", topDecks) : "Chưa có bộ đề công khai";
            return Json(new { reply = $"Hiện CardNest có các bộ thẻ nổi bật: {list}. Bạn có thể vào mục Luyện tập & Bài thi để học ngay!" });
        }

        if (msg.Contains("xp") || msg.Contains("huy hiệu") || msg.Contains("điểm"))
        {
            var user = User.Identity?.IsAuthenticated == true ? await _userManager.GetUserAsync(User) : null;
            var xpNote = user != null ? $" Bạn hiện đang có {user.XP} XP và chuỗi {user.StreakDays} ngày." : "";
            return Json(new
            {
                reply = $"Mỗi bài thi hoàn thành bạn nhận 10 XP + 10 XP cho mỗi câu trả lời đúng. Khi đạt mốc 50, 200, 500, 1000 XP bạn sẽ tự động mở khóa huy hiệu tương ứng!{xpNote}"
            });
        }

        if (msg.Contains("lớp") || msg.Contains("mã lớp") || msg.Contains("tham gia"))
        {
            return Json(new
            {
                reply = "Để tham gia lớp học, bạn đăng nhập vai trò Học sinh → vào mục 'Lớp học của tôi' → nhập Mã lớp do giáo viên cung cấp (ví dụ mã mẫu: K18A26)."
            });
        }

        if (msg.Contains("duyệt") || msg.Contains("giáo viên"))
        {
            return Json(new
            {
                reply = "Tài khoản Giáo viên sau khi đăng ký cần được Admin duyệt mới có thể đăng nhập. Bộ đề mới của giáo viên cũng có thể được Admin duyệt để hiển thị công khai."
            });
        }

        return Json(new
        {
            reply = "Họt Bot đã ghi nhận câu hỏi của bạn! Bạn có thể hỏi mình về: 'gợi ý bộ thẻ', 'cách tính XP và huy hiệu', hoặc 'cách tham gia lớp học'."
        });
    }
}

