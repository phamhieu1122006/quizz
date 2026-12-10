using quizz.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace quizz.Data;

public static class DbInitializer
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        await context.Database.MigrateAsync();

        string[] roles = ["Admin", "Teacher", "Student"];
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        var admin = await EnsureUserAsync(userManager, "admin@cardnest.vn", "Quản trị viên", "Admin@123", "Admin", isApproved: true, xp: 500, streak: 10);
        var teacher = await EnsureUserAsync(userManager, "thuha@school.edu.vn", "Trần Thu Hà", "Teacher@123", "Teacher", isApproved: true, xp: 200, streak: 5);
        await EnsureUserAsync(userManager, "pending.teacher@school.edu.vn", "Phạm Văn Nam (Chờ duyệt)", "Teacher@123", "Teacher", isApproved: false, xp: 0, streak: 0);
        var student1 = await EnsureUserAsync(userManager, "minhanh@email.com", "Nguyễn Minh Anh", "Student@123", "Student", isApproved: true, xp: 350, streak: 6);
        var student2 = await EnsureUserAsync(userManager, "quochuy@email.com", "Trần Quốc Huy", "Student@123", "Student", isApproved: true, xp: 120, streak: 2);

        if (!await context.Topics.AnyAsync())
        {
            context.Topics.AddRange(
                new Topic { Name = "Ngoại ngữ", Slug = "lang", Description = "Từ vựng và ngữ pháp tiếng Anh, tiếng Nhật", Icon = "🌐" },
                new Topic { Name = "Khoa học", Slug = "sci", Description = "Toán học, Vật lý, Sinh học và Hóa học", Icon = "🔬" },
                new Topic { Name = "Tin học", Slug = "it", Description = "Lập trình, Cấu trúc dữ liệu và Giải thuật", Icon = "💻" }
            );
            await context.SaveChangesAsync();
        }

        var topicLang = await context.Topics.FirstAsync(t => t.Slug == "lang");
        var topicSci = await context.Topics.FirstAsync(t => t.Slug == "sci");
        var topicIt = await context.Topics.FirstAsync(t => t.Slug == "it");

        if (!await context.Decks.AnyAsync())
        {
            var deckMath = new Deck
            {
                Title = "Giải tích 1 – Giữa kỳ",
                Description = "Đạo hàm, giới hạn, nguyên hàm và tích phân cơ bản",
                TopicId = topicSci.Id,
                CreatedById = teacher.Id,
                DurationMinutes = 30,
                Status = DeckStatus.Approved,
                IsPublic = true,
                ShuffleQuestions = true,
                ColorClass = "c2",
                BadgeText = "∑"
            };

            var deckIelts = new Deck
            {
                Title = "Từ vựng IELTS 6.5+",
                Description = "Bộ từ vựng học thuật thiết yếu cho kỳ thi IELTS",
                TopicId = topicLang.Id,
                CreatedById = teacher.Id,
                DurationMinutes = 20,
                Status = DeckStatus.Approved,
                IsPublic = true,
                ShuffleQuestions = true,
                ColorClass = "c1",
                BadgeText = "Aa"
            };

            var deckIt = new Deck
            {
                Title = "Cấu trúc dữ liệu cơ bản",
                Description = "Mảng, danh sách liên kết, ngăn xếp, hàng đợi và cây",
                TopicId = topicIt.Id,
                CreatedById = teacher.Id,
                DurationMinutes = 25,
                Status = DeckStatus.Approved,
                IsPublic = true,
                ShuffleQuestions = true,
                ColorClass = "c3",
                BadgeText = "{ }"
            };

            var deckPending = new Deck
            {
                Title = "Chương 3 – Đồ thị",
                Description = "Các thuật toán duyệt đồ thị BFS, DFS và đường đi ngắn nhất",
                TopicId = topicIt.Id,
                CreatedById = teacher.Id,
                DurationMinutes = 45,
                Status = DeckStatus.PendingApproval,
                IsPublic = true,
                ShuffleQuestions = true,
                ColorClass = "c6",
                BadgeText = "G"
            };

            context.Decks.AddRange(deckMath, deckIelts, deckIt, deckPending);
            await context.SaveChangesAsync();

            AddQuestion(context, deckMath.Id, "Đạo hàm của hàm số sin(x) là gì?", "Công thức lượng giác cơ bản: (sin x)' = cos x", DifficultyLevel.Easy, 1,
                ("cos(x)", true), ("−cos(x)", false), ("−sin(x)", false), ("tan(x)", false));
            AddQuestion(context, deckMath.Id, "Giới hạn của sin(x)/x khi x → 0 bằng bao nhiêu?", "Giới hạn cơ bản: lim(x→0) sin(x)/x = 1", DifficultyLevel.Easy, 2,
                ("0", false), ("1", true), ("∞", false), ("Không tồn tại", false));
            AddQuestion(context, deckMath.Id, "Nguyên hàm của 2x là?", "∫2x dx = x² + C", DifficultyLevel.Easy, 3,
                ("x² + C", true), ("2x² + C", false), ("x + C", false), ("2 + C", false));
            AddQuestion(context, deckMath.Id, "Đạo hàm của eˣ là?", "Hàm mũ cơ số e có đạo hàm bằng chính nó", DifficultyLevel.Easy, 4,
                ("eˣ", true), ("x·eˣ⁻¹", false), ("ln x", false), ("1/x", false));
            AddQuestion(context, deckMath.Id, "Đạo hàm của f(x) = x³ tại x = 2 bằng?", "f'(x) = 3x² ⇒ f'(2) = 3·4 = 12", DifficultyLevel.Medium, 5,
                ("6", false), ("8", false), ("12", true), ("4", false));
            AddQuestion(context, deckMath.Id, "Tích phân của x từ 0 đến 1 bằng?", "∫₀¹ x dx = [x²/2]₀¹ = 1/2", DifficultyLevel.Medium, 6,
                ("0", false), ("1/2", true), ("1", false), ("2", false));

            AddQuestion(context, deckIelts.Id, "Từ 'Photosynthesis' có nghĩa tiếng Việt là gì?", "Quá trình cây xanh chuyển ánh sáng thành năng lượng hóa học", DifficultyLevel.Easy, 1,
                ("Quang hợp", true), ("Hô hấp tế bào", false), ("Bay hơi", false), ("Thẩm thấu", false));
            AddQuestion(context, deckIelts.Id, "Đồng nghĩa với 'Ubiquitous' là gì?", "Ubiquitous = có mặt ở khắp mọi nơi (omnipresent)", DifficultyLevel.Hard, 2,
                ("Hiếm gặp", false), ("Có mặt khắp nơi", true), ("Tạm thời", false), ("Phức tạp", false));
            AddQuestion(context, deckIelts.Id, "Từ 'Mitigate' có nghĩa là gì?", "Mitigate = làm dịu bớt, giảm nhẹ tác động", DifficultyLevel.Medium, 3,
                ("Làm giảm nhẹ", true), ("Làm trầm trọng thêm", false), ("Bỏ qua", false), ("Khuyến khích", false));

            AddQuestion(context, deckIt.Id, "Độ phức tạp thời gian của tìm kiếm nhị phân (Binary Search) là?", "Mỗi bước chia đôi không gian tìm kiếm: O(log n)", DifficultyLevel.Medium, 1,
                ("O(1)", false), ("O(log n)", true), ("O(n)", false), ("O(n log n)", false));
            AddQuestion(context, deckIt.Id, "Cấu trúc dữ liệu Stack hoạt động theo nguyên tắc nào?", "LIFO: Last In, First Out", DifficultyLevel.Easy, 2,
                ("FIFO", false), ("LIFO", true), ("Ngẫu nhiên", false), ("Ưu tiên", false));

            AddQuestion(context, deckPending.Id, "Thuật toán BFS sử dụng cấu trúc dữ liệu nào?", "BFS duyệt theo chiều rộng bằng Queue", DifficultyLevel.Easy, 1,
                ("Stack", false), ("Queue", true), ("Heap", false), ("Trie", false));

            await context.SaveChangesAsync();
        }

        if (!await context.Classrooms.AnyAsync())
        {
            var classroom = new Classroom
            {
                Name = "CNTT-K18A",
                JoinCode = "K18A26",
                Description = "Lớp học phần Giải tích & Cấu trúc dữ liệu K18A",
                TeacherId = teacher.Id
            };
            context.Classrooms.Add(classroom);
            await context.SaveChangesAsync();

            context.ClassMembers.AddRange(
                new ClassMember { ClassroomId = classroom.Id, StudentId = student1.Id },
                new ClassMember { ClassroomId = classroom.Id, StudentId = student2.Id }
            );

            var mathDeck = await context.Decks.FirstAsync(d => d.Title.Contains("Giải tích"));
            var itDeck = await context.Decks.FirstAsync(d => d.Title.Contains("Cấu trúc"));
            context.ClassAssignments.AddRange(
                new ClassAssignment { ClassroomId = classroom.Id, DeckId = mathDeck.Id, DueDate = DateTime.UtcNow.AddDays(7) },
                new ClassAssignment { ClassroomId = classroom.Id, DeckId = itDeck.Id, DueDate = DateTime.UtcNow.AddDays(10) }
            );
            await context.SaveChangesAsync();
        }

        if (!await context.Badges.AnyAsync())
        {
            var badges = new[]
            {
                new Badge { Name = "Khởi đầu", Description = "Hoàn thành bài kiểm tra đầu tiên", Icon = "🌱", RequiredXp = 50 },
                new Badge { Name = "Chăm chỉ", Description = "Đạt 200 XP tích lũy", Icon = "🔥", RequiredXp = 200 },
                new Badge { Name = "Học giả", Description = "Đạt 500 XP tích lũy", Icon = "🎓", RequiredXp = 500 },
                new Badge { Name = "Bậc thầy", Description = "Đạt 1000 XP tích lũy", Icon = "👑", RequiredXp = 1000 }
            };
            context.Badges.AddRange(badges);
            await context.SaveChangesAsync();

            var starterBadge = badges[0];
            var streakBadge = badges[1];
            context.UserBadges.AddRange(
                new UserBadge { UserId = student1.Id, BadgeId = starterBadge.Id },
                new UserBadge { UserId = student1.Id, BadgeId = streakBadge.Id },
                new UserBadge { UserId = student2.Id, BadgeId = starterBadge.Id }
            );
            await context.SaveChangesAsync();
        }

        if (!await context.ExamAttempts.AnyAsync())
        {
            var mathDeck = await context.Decks.Include(d => d.Questions).FirstAsync(d => d.Title.Contains("Giải tích"));
            context.ExamAttempts.Add(new ExamAttempt
            {
                DeckId = mathDeck.Id,
                StudentId = student1.Id,
                StartedAt = DateTime.UtcNow.AddDays(-1),
                EndsAt = DateTime.UtcNow.AddDays(-1).AddMinutes(30),
                SubmittedAt = DateTime.UtcNow.AddDays(-1).AddMinutes(18),
                Score = 8.3,
                CorrectCount = 5,
                TotalQuestions = mathDeck.Questions.Count,
                EarnedXp = 70,
                IsCompleted = true,
                Mode = "Exam"
            });
            await context.SaveChangesAsync();
        }

        if (!await context.ErrorReports.AnyAsync())
        {
            var sampleQuestion = await context.Questions.FirstAsync();
            context.ErrorReports.Add(new ErrorReport
            {
                QuestionId = sampleQuestion.Id,
                DeckId = sampleQuestion.DeckId,
                ReporterId = student1.Id,
                Title = "Góp ý hiển thị ký hiệu toán học",
                Description = "Nên bổ sung giải thích chi tiết hơn cho câu hỏi đạo hàm sin(x).",
                Status = ReportStatus.Pending
            });
            await context.SaveChangesAsync();
        }
    }

    private static async Task<ApplicationUser> EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string fullName,
        string password,
        string role,
        bool isApproved,
        int xp,
        int streak)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user == null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = fullName,
                IsApproved = isApproved,
                XP = xp,
                StreakDays = streak,
                LastStudyDate = DateTime.UtcNow
            };
            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded)
            {
                throw new InvalidOperationException($"Failed to seed user {email}: {string.Join(", ", result.Errors.Select(e => e.Description))}");
            }
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            await userManager.AddToRoleAsync(user, role);
        }

        return user;
    }

    private static void AddQuestion(
        ApplicationDbContext context,
        int deckId,
        string content,
        string explanation,
        DifficultyLevel difficulty,
        int orderIndex,
        params (string Text, bool IsCorrect)[] options)
    {
        var question = new Question
        {
            DeckId = deckId,
            Content = content,
            Explanation = explanation,
            Difficulty = difficulty,
            OrderIndex = orderIndex
        };

        for (int i = 0; i < options.Length; i++)
        {
            question.Options.Add(new AnswerOption
            {
                Text = options[i].Text,
                IsCorrect = options[i].IsCorrect,
                OrderIndex = i + 1
            });
        }

        context.Questions.Add(question);
    }
}

