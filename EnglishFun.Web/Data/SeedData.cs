using System.Text.Json;
using EnglishFun.Web.Models;
using EnglishFun.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
namespace EnglishFun.Web.Data;

public static class SeedData
{
    private static readonly string[][] PlacementBank =
    [
        // Level 1 (A1) - 12 distinct questions across grammar, vocabulary, daily communication
        [
            "She ___ a teacher at our local primary school.|is|are|am|be",
            "I usually eat ___ apple after lunch.|an|a|some|any",
            "They ___ football in the park every Sunday.|play|plays|playing|played",
            "We ___ ready for the morning class.|are|is|am|be",
            "My brother ___ coffee in the morning.|doesn't drink|don't drink|isn't drink|not drink",
            "There are twenty ___ in this classroom.|students|student|child|person",
            "___ you live near the train station?|Do|Does|Are|Is",
            "Look! The bus ___ right now.|is coming|comes|come|came",
            "My birthday is ___ October.|in|on|at|to",
            "Can you help ___ carry these books?|me|I|my|mine",
            "Choose the opposite of 'expensive': This bag is very ___.|cheap|heavy|modern|narrow",
            "Where ___ your parents work?|do|does|are|is"
        ],
        // Level 2 (A2) - 12 distinct questions across past simple, quantifiers, comparatives, everyday vocabulary
        [
            "We ___ to Da Nang with our family last summer.|went|go|gone|going",
            "There isn't ___ milk left in the refrigerator.|much|many|few|several",
            "This laptop is ___ than the old model.|cheaper|cheap|cheapest|more cheap",
            "He has worked at this hospital ___ five years.|for|since|during|by",
            "While I ___ dinner, the phone suddenly rang.|was cooking|cooked|cook|am cooking",
            "You ___ wear a helmet when riding a motorbike.|must|may|could|would",
            "She bought a ___ dress for the wedding ceremony.|beautiful silk|silk beautiful|beautifully silk|silk beauty",
            "Have you ___ visited the Imperial City of Hue?|ever|never|yet|already",
            "We decided ___ an early flight to avoid traffic.|to book|booking|book|booked",
            "The supermarket is ___ the bank and the post office.|between|among|under|through",
            "I didn't buy the jacket ___ it was too small.|because|although|so|but",
            "Could you please turn ___ the music? I'm studying.|down|into|over|after"
        ],
        // Level 3 (B1) - 12 distinct questions across conditionals, passive voice, present perfect, workplace vocabulary
        [
            "If it rains tomorrow, we ___ the outdoor workshop indoors.|will hold|would hold|held|have held",
            "Our department has used this software ___ 2022.|since|for|during|until",
            "The quarterly safety report ___ by the manager yesterday.|was reviewed|is reviewing|has reviewed|reviewed",
            "Would you mind ___ the conference room window?|opening|open|opened|to open",
            "She asked me where I ___ the previous weekend.|had spent|spend|have spent|will spend",
            "The technician ___ repaired our server was very thorough.|who|which|whose|whom",
            "You had better ___ your application before Friday.|submit|to submit|submitting|submitted",
            "Despite the heavy traffic, everyone arrived ___ time.|on|at|by|with",
            "We need to ___ a practical solution to reduce packaging waste.|come up with|look down on|run out of|put up with",
            "Neither the clients nor the supervisor ___ available at the moment.|is|are|were|be",
            "He isn't used to ___ in front of large audiences yet.|speaking|speak|spoke|spoken",
            "The training session was postponed ___ several speakers fell ill.|because|despite|unless|whereas"
        ],
        // Level 4 (B2) - 12 distinct questions across counterfactuals, future perfect, relative clauses, academic collocations
        [
            "If I had more free time this semester, I ___ a programming course.|would take|will take|took|had taken",
            "Despite ___ exhausted after the flight, she attended the briefing.|being|be|was|been",
            "By next June, the engineering team ___ the new bridge.|will have completed|completed|complete|was completing",
            "The proposal, ___ was submitted just before the deadline, won approval.|which|that|what|who",
            "I wish I ___ more attention during the financial seminar last week.|had paid|paid|pay|would pay",
            "The company is having its security system ___ this weekend.|upgraded|upgrade|upgrading|to upgrade",
            "Hardly anyone expected the startup to ___ such rapid growth.|achieve|make|do|arrive",
            "You can borrow the laboratory equipment ___ you return it by Monday.|provided that|even if|in case of|unless",
            "The director demanded that the audit report ___ immediately.|be released|is released|was released|released",
            "Having ___ all the evidence, the panel reached a unanimous verdict.|examined|examine|examining|to examine",
            "Sales rose by 15%, ___ exceeded our initial forecast.|which|what|that|who",
            "The new regulations will take ___ at the beginning of next month.|effect|affect|place|part"
        ],
        // Level 5 (C1) - 12 distinct questions across inversion, formal connectors, mixed conditionals, advanced lexis
        [
            "Not only ___ the project deadline, but she also reduced total costs.|did she meet|she met|she did meet|had she meet",
            "The initiative remains financially viable, ___ the initial setup expense.|notwithstanding|although|whereas|because",
            "Were the central bank to raise interest rates, borrowing ___ sharply.|would decline|will decline|declines|has declined",
            "It is imperative that every researcher ___ to the ethical guidelines.|adhere|adheres|adhered|adhering",
            "Had the sensor failure been detected earlier, the shutdown ___ prevented.|could have been|can be|would be|was",
            "Little ___ how profoundly the discovery would reshape modern medicine.|did they realize|they realized|realized they|had they realize",
            "The study highlights a strong ___ between sleep quality and memory retention.|correlation|collision|concession|compulsion",
            "Under no circumstances ___ confidential client records be shared externally.|should|mustn't|ought|need",
            "The new policy aims to ___ economic disparities across rural regions.|alleviate|aggravate|allocate|alienate",
            "So intricate ___ the restoration process that it required three years.|was|were|did|had",
            "Much as I ___ his dedication, I cannot endorse the proposed budget.|admire|am admiring|will admire|admired",
            "The committee rejected the plan on the ___ that it lacked empirical support.|grounds|bases|reasons|causes"
        ],
        // Level 6 (C2) - 12 distinct questions across literary/academic inversion, nuanced register, idioms, precision vocabulary
        [
            "Scarcely ___ the symposium commenced when a power outage disrupted the hall.|had|did|has|was",
            "His critique rests on a methodological distinction that is, at best, ___.|tenuous|ubiquitous|unequivocal|immutable",
            "The preliminary data do not ___ such a sweeping generalization.|warrant|defer|exacerbate|preclude",
            "Recent archaeological findings call into ___ the prevailing migration theory.|question|answer|thought|opinion",
            "No sooner had the treaty been ratified ___ border tariffs were abolished.|than|when|then|that",
            "Her keynote address was a model of ___, conveying complex ideas in few words.|conciseness|redundancy|ambiguity|diffidence",
            "Far from ___ the dispute, the mediator's remarks only inflamed tensions.|assuaging|provoking|compounding|instigating",
            "The author's early manuscripts pale in ___ with her mature novels.|comparison|contrast|relation|proportion",
            "Be that as it ___, the board must still account for the missing funds.|may|might|can|should",
            "The regulator's report is a ___ indictment of lax oversight in the sector.|scathing|benign|cursory|placid",
            "Only by integrating both datasets ___ the underlying seasonal trend.|can we discern|we can discern|discern we|do discern we",
            "His ostensibly neutral summary was in fact ___ with subtle bias.|rife|bereft|immune|devoid"
        ]
    ];

    public static async Task InitializeAsync(AppDbContext db, bool demo, IConfiguration config)
    {
        await LearningContentSeeder.SeedAsync(db);
        await PracticeContentSeeder.SeedAsync(db);

        if (!await db.Courses.AnyAsync())
        {
            var initialCourses = new[]
            {
                ("general", "Tiếng Anh mỗi ngày", "A1"),
                ("toeic", "TOEIC cho công việc", "B1"),
                ("ielts", "IELTS & tư duy học thuật", "B2")
            };

            var lessonTitles = new[]
            {
                "Chào hỏi và làm quen",
                "Học tập và công việc",
                "Kể câu chuyện của bạn"
            };

            foreach (var (track, title, cefr) in initialCourses)
            {
                var course = new Course
                {
                    Title = title,
                    Track = track,
                    Cefr = cefr,
                    Description = "Các bài học ngắn giúp bạn thực hành, ghi nhớ và tiến bộ từng ngày."
                };

                for (var i = 1; i <= 3; i++)
                {
                    var lesson = new Lesson
                    {
                        Title = lessonTitles[i - 1],
                        Order = i
                    };

                    lesson.Questions.AddRange([
                        new Question
                        {
                            Type = "mcq",
                            Prompt = "Chọn câu đúng về ngữ pháp.",
                            OptionsJson = JsonSerializer.Serialize(new[] { "She works in Hanoi.", "She work in Hanoi.", "She working in Hanoi." }),
                            Answer = "She works in Hanoi.",
                            Explanation = "Chủ ngữ She đi với động từ works ở hiện tại đơn."
                        },
                        new Question
                        {
                            Type = "matching",
                            Prompt = "Ghép từ tiếng Anh với nghĩa tương ứng.",
                            PairsJson = "{\"learn\":\"học\",\"journey\":\"hành trình\",\"practice\":\"luyện tập\"}",
                            Answer = "{\"learn\":\"học\",\"journey\":\"hành trình\",\"practice\":\"luyện tập\"}",
                            Explanation = "learn: học · journey: hành trình · practice: luyện tập."
                        },
                        new Question
                        {
                            Type = "order",
                            Prompt = "Sắp xếp các từ thành câu hoàn chỉnh.",
                            OptionsJson = JsonSerializer.Serialize(new[] { "English", "every", "I", "day", "study" }),
                            Answer = "I study English every day",
                            Explanation = "I study English every day: Tôi học tiếng Anh mỗi ngày."
                        },
                        new Question
                        {
                            Type = "listening",
                            Prompt = "Nghe và điền từ còn thiếu: I enjoy ___ English.",
                            AudioText = "I enjoy learning English.",
                            Answer = "learning",
                            Explanation = "Sau enjoy, dùng động từ thêm -ing."
                        },
                        new Question
                        {
                            Type = "fill",
                            Prompt = "She ___ to school every morning.",
                            Answer = "goes",
                            Explanation = "Ở hiện tại đơn, chủ ngữ She đi với goes."
                        }
                    ]);

                    course.Lessons.Add(lesson);
                }

                db.Courses.Add(course);
            }
        }

        await EnsureDistinctPlacementBankAsync(db);
        await EnsureAdvancedC1CourseAsync(db);
        await EnsureAdvancedVocabularyAsync(db);
        await EnsureCoachTopicsAsync(db);

        if (demo)
        {
            var demoAccounts = new[]
            {
                ("student@demo.local", "Student", "Nguyễn Minh Anh"),
                ("admin@demo.local", "Admin", "Quản trị demo")
            };

            foreach (var (email, role, name) in demoAccounts)
            {
                if (!await db.Users.AnyAsync(u => u.Email == email))
                {
                    var user = new AppUser
                    {
                        Name = name,
                        Email = email,
                        Role = role,
                        Cefr = "B1"
                    };
                    user.PasswordHash = new PasswordHasher<AppUser>().HashPassword(
                        user,
                        Guid.NewGuid().ToString() + Guid.NewGuid());
                    db.Users.Add(user);
                }
            }
        }

        var adminEmail = config["Admin:Email"];
        var adminPassword = config["Admin:Password"];
        if (!demo && !string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrEmpty(adminPassword))
        {
            if (adminPassword.Length < 12)
            {
                throw new InvalidOperationException("Mật khẩu quản trị cần ít nhất 12 ký tự.");
            }

            var email = adminEmail.Trim().ToLowerInvariant();
            if (!await db.Users.AnyAsync(u => u.Email == email))
            {
                var user = new AppUser
                {
                    Name = "Quản trị viên",
                    Email = email,
                    Role = "Admin",
                    Cefr = "C2"
                };
                user.PasswordHash = new PasswordHasher<AppUser>().HashPassword(user, adminPassword);
                db.Users.Add(user);
            }
        }

        await db.SaveChangesAsync();
    }

    private static async Task EnsureDistinctPlacementBankAsync(AppDbContext db)
    {
        var existingPlacement = await db.Questions
            .Where(q => q.Placement)
            .ToListAsync();

        var seenPromptKeys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var q in existingPlacement)
        {
            var promptKey = LearningRules.PlacementPromptKey(q);
            var isLegacyTemplate = q.Prompt.Contains("(Tình huống", StringComparison.OrdinalIgnoreCase);

            if (isLegacyTemplate || string.IsNullOrWhiteSpace(promptKey) || !seenPromptKeys.Add(promptKey))
            {
                // Retire legacy/duplicate placement questions without deleting historical user records
                q.Placement = false;
            }
        }

        for (var level = 1; level <= 6; level++)
        {
            var items = PlacementBank[level - 1];
            for (var i = 0; i < items.Length; i++)
            {
                var parts = items[i].Split('|');
                var prompt = parts[0];
                var promptKey = LearningRules.NormalizePlacementText(prompt);
                if (!seenPromptKeys.Add(promptKey))
                {
                    continue;
                }

                var choices = parts.Skip(1).ToArray();
                var rotate = i % choices.Length;
                db.Questions.Add(new Question
                {
                    Placement = true,
                    Level = level,
                    Type = "mcq",
                    Prompt = prompt,
                    OptionsJson = JsonSerializer.Serialize(choices.Skip(rotate).Concat(choices.Take(rotate))),
                    Answer = parts[1],
                    Explanation = "Đáp án đúng: " + parts[1]
                });
            }
        }
    }

    private static async Task EnsureCoachTopicsAsync(AppDbContext db)
    {
        if (await db.CoachTopics.AnyAsync())
        {
            return;
        }

        var topics = new List<CoachTopic>
        {
            new()
            {
                Kind = "writing", Exam = "general", Order = 1,
                Title = "Hành trình đáng nhớ nhất của bạn",
                Prompt = "Describe a memorable journey you have taken and explain why it had a lasting impact on you.",
                SuggestedOutlineJson = JsonSerializer.Serialize(new[]
                {
                    "Mở bài: Giới thiệu điểm đến, thời gian và người đồng hành.",
                    "Thân bài 1: Những trải nghiệm hoặc sự kiện nổi bật trong chuyến đi.",
                    "Thân bài 2: Thử thách gặp phải hoặc bài học mới bạn khám phá.",
                    "Kết bài: Ý nghĩa lâu dài của chuyến đi đối với góc nhìn của bạn."
                }),
                TimeLimitMinutes = 20, MinWords = 120, MaxWords = 250
            },
            new()
            {
                Kind = "writing", Exam = "general", Order = 2,
                Title = "Thói quen giúp bạn học tập hiệu quả mỗi ngày",
                Prompt = "Write about a daily habit that helps you learn or work more effectively, and give specific examples.",
                SuggestedOutlineJson = JsonSerializer.Serialize(new[]
                {
                    "Mở bài: Nêu thói quen chính và lý do bạn bắt đầu duy trì nó.",
                    "Thân bài: Cách bạn thực hiện thói quen mỗi ngày kèm ví dụ thực tế.",
                    "Kết bài: Kết quả tích cực đạt được và lời khuyên cho người đọc."
                }),
                TimeLimitMinutes = 20, MinWords = 120, MaxWords = 250
            },
            new()
            {
                Kind = "writing", Exam = "ielts", Order = 3,
                Title = "IELTS Writing Task 2 · AI & Tương lai Giáo dục Đại học",
                Prompt = "Some people believe that artificial intelligence tools will replace traditional classroom teaching in universities, while others argue that human teachers remain indispensable. Discuss both views and give your own opinion.",
                SuggestedOutlineJson = JsonSerializer.Serialize(new[]
                {
                    "Introduction: Paraphrase the prompt + state clear thesis supporting a blended approach.",
                    "Body Paragraph 1: Benefits of AI in education (personalized pacing, instant feedback, 24/7 accessibility).",
                    "Body Paragraph 2: Why human educators are irreplaceable (critical thinking mentorship, empathy, ethical guidance).",
                    "Conclusion: Summarize main arguments and restate balanced final position."
                }),
                TimeLimitMinutes = 40, MinWords = 250, MaxWords = 350
            },
            new()
            {
                Kind = "writing", Exam = "ielts", Order = 4,
                Title = "IELTS Writing Task 2 · Làm việc từ xa & Đô thị hóa",
                Prompt = "In many countries, an increasing number of professionals are choosing to work remotely from home rather than commuting to central offices. Do the advantages of this trend outweigh the disadvantages?",
                SuggestedOutlineJson = JsonSerializer.Serialize(new[]
                {
                    "Introduction: Introduce the rise of remote work + state thesis that advantages outweigh drawbacks.",
                    "Body Paragraph 1: Key drawbacks (isolation, blurred work-life boundaries, slower spontaneous collaboration).",
                    "Body Paragraph 2: Stronger benefits (reduced commuting emissions, lower living costs, global talent access).",
                    "Conclusion: Reaffirm why flexible remote work yields a net positive societal impact."
                }),
                TimeLimitMinutes = 40, MinWords = 250, MaxWords = 350
            },
            new()
            {
                Kind = "writing", Exam = "toeic", Order = 5,
                Title = "TOEIC Opinion Essay · Đào tạo kỹ năng mềm tại doanh nghiệp",
                Prompt = "Do you agree or disagree with the following statement? 'Companies should invest as much budget in soft-skills communication training as they do in technical equipment.' Give specific reasons and examples to support your opinion.",
                SuggestedOutlineJson = JsonSerializer.Serialize(new[]
                {
                    "Mở bài: Khẳng định rõ quan điểm đồng tình với nhận định.",
                    "Luận điểm 1: Giao tiếp hiệu quả giúp giảm sai sót khi phối hợp liên phòng ban.",
                    "Luận điểm 2: Kỹ năng đàm phán và chăm sóc khách hàng trực tiếp gia tăng doanh thu.",
                    "Kết bài: Tóm lược lợi ích kép khi kết hợp hạ tầng kỹ thuật và năng lực con người."
                }),
                TimeLimitMinutes = 30, MinWords = 200, MaxWords = 320
            },
            new()
            {
                Kind = "writing", Exam = "toeic", Order = 6,
                Title = "TOEIC Business Email · Đề xuất cải tiến quy trình họp tuần",
                Prompt = "Write a professional proposal email to your department director suggesting ways to make weekly project status meetings shorter and more productive.",
                SuggestedOutlineJson = JsonSerializer.Serialize(new[]
                {
                    "Subject & Salutation: Tiêu đề rõ ràng và lời chào trang trọng tới Giám đốc bộ phận.",
                    "Current Issue: Nêu ngắn gọn tình trạng họp kéo dài làm giảm thời gian thực thi.",
                    "Proposed Solutions: Gửi báo cáo tiến độ bằng văn bản trước 24h; giới hạn 20 phút chỉ bàn điểm nghẽn.",
                    "Call to Action & Sign-off: Đề xuất thử nghiệm trong 2 tuần tới và lời kết lịch sự."
                }),
                TimeLimitMinutes = 20, MinWords = 140, MaxWords = 240
            },
            new()
            {
                Kind = "speaking", Exam = "general", Order = 7,
                Title = "Giới thiệu bản thân & Mục tiêu nghề nghiệp",
                Prompt = "Introduce yourself, your current field of study or work, and explain how improving your English communication will support your career goals over the next three years.",
                SuggestedOutlineJson = JsonSerializer.Serialize(new[]
                {
                    "1. Background: Chuyên ngành/công việc hiện tại và sở trường chính.",
                    "2. English Motivation: Tình huống thực tế bạn cần sử dụng tiếng Anh.",
                    "3. 3-Year Goal: Mục tiêu nghề nghiệp cụ thể khi làm chủ giao tiếp quốc tế."
                }),
                TimeLimitMinutes = 3, MinWords = 80, MaxWords = 180
            },
            new()
            {
                Kind = "speaking", Exam = "general", Order = 8,
                Title = "Kể về một kỹ năng thực tế bạn tự học thành công",
                Prompt = "Talk about a practical skill (such as coding, cooking, photography, or public speaking) that you taught yourself outside of formal classes.",
                SuggestedOutlineJson = JsonSerializer.Serialize(new[]
                {
                    "1. What & Why: Kỹ năng đó là gì và động lực khiến bạn bắt đầu.",
                    "2. Learning Process: Nguồn tài liệu và cách bạn vượt qua khó khăn ban đầu.",
                    "3. Outcome: Cách bạn ứng dụng kỹ năng đó vào cuộc sống hiện tại."
                }),
                TimeLimitMinutes = 3, MinWords = 80, MaxWords = 180
            },
            new()
            {
                Kind = "speaking", Exam = "ielts", Order = 9,
                Title = "IELTS Speaking Part 2 · Một cuốn sách hoặc bộ phim thay đổi góc nhìn",
                Prompt = "Describe a book, article, or documentary that significantly changed the way you think about an important topic. You should say: what it was about, how you discovered it, what key idea stood out, and explain why it influenced your perspective.",
                SuggestedOutlineJson = JsonSerializer.Serialize(new[]
                {
                    "Opening Hook: Tên tác phẩm, chủ đề chính và hoàn cảnh bạn tiếp cận.",
                    "Core Content: Luận điểm hoặc câu chuyện cốt lõi gây ấn tượng mạnh nhất.",
                    "Personal Reflection: Sự thay đổi trong tư duy hoặc hành động của bạn sau đó."
                }),
                TimeLimitMinutes = 2, MinWords = 130, MaxWords = 240
            },
            new()
            {
                Kind = "speaking", Exam = "ielts", Order = 10,
                Title = "IELTS Speaking Part 3 · Cân bằng giữa phát triển kinh tế và bảo vệ môi trường",
                Prompt = "In what ways can governments and businesses balance rapid economic growth with environmental sustainability, and what role should individual citizens play?",
                SuggestedOutlineJson = JsonSerializer.Serialize(new[]
                {
                    "Direct Answer: Khẳng định tăng trưởng xanh đòi hỏi phối hợp từ cả 3 phía.",
                    "Policy & Corporate Level: Thuế carbon, ưu đãi năng lượng tái tạo và chuỗi cung ứng tuần hoàn.",
                    "Individual Role: Tiêu dùng có trách nhiệm và giám sát cộng đồng."
                }),
                TimeLimitMinutes = 3, MinWords = 120, MaxWords = 220
            },
            new()
            {
                Kind = "speaking", Exam = "toeic", Order = 11,
                Title = "TOEIC Speaking · Trình bày giải pháp khi dự án có nguy cơ trễ hạn",
                Prompt = "Imagine a key software deliverable is two days behind schedule due to unexpected testing bugs. Explain to your team lead how you plan to prioritize fixes and keep the client informed.",
                SuggestedOutlineJson = JsonSerializer.Serialize(new[]
                {
                    "1. Situation Summary: Nêu rõ nguyên nhân chậm tiến độ và mức độ ảnh hưởng.",
                    "2. Action Plan: Ưu tiên xử lý lỗi nghiêm trọng (blocker) trước, phân bổ lại nhân sự kiểm thử.",
                    "3. Client Communication: Chủ động gửi lịch bàn giao cập nhật kèm bản demo phần đã hoàn tất."
                }),
                TimeLimitMinutes = 2, MinWords = 90, MaxWords = 180
            },
            new()
            {
                Kind = "speaking", Exam = "toeic", Order = 12,
                Title = "TOEIC Speaking · Đánh giá ưu điểm của mô hình làm việc kết hợp (Hybrid Work)",
                Prompt = "State your opinion on whether a hybrid work schedule (three days in the office, two days remote) is the most effective arrangement for modern teams. Support your answer with specific examples.",
                SuggestedOutlineJson = JsonSerializer.Serialize(new[]
                {
                    "1. Position: Đồng tình mô hình Hybrid tối ưu cả sự gắn kết lẫn sự tập trung.",
                    "2. Office Days: Thuận lợi cho họp chiến lược, đào tạo nhân sự mới và gắn kết đội ngũ.",
                    "3. Remote Days: Giảm thời gian di chuyển, tăng hiệu suất cho các công việc cần tập trung sâu."
                }),
                TimeLimitMinutes = 2, MinWords = 90, MaxWords = 180
            }
        };

        db.CoachTopics.AddRange(topics);
    }

    private static async Task EnsureAdvancedC1CourseAsync(AppDbContext db)
    {
        if (await db.Courses.AnyAsync(c => c.Cefr == "C1"))
        {
            return;
        }

        var c1Course = new Course
        {
            Title = "Tiếng Anh Chuyên ngành & Học thuật C1",
            Track = "academic",
            Cefr = "C1",
            Description = "Rèn luyện đảo ngữ học thuật, phản biện lập luận và giao tiếp chuyên sâu cho người học trình độ cao (C1–C2)."
        };

        var c1Lessons = new (int Order, string Title, Question[] Questions)[]
        {
            (1, "Đảo ngữ & cấu trúc nhấn mạnh học thuật", [
                new Question
                {
                    Type = "mcq",
                    Prompt = "Not only ___ the research budget, but the team also delivered ahead of schedule.",
                    OptionsJson = JsonSerializer.Serialize(new[] { "did they optimize", "they optimized", "they did optimize", "optimized they" }),
                    Answer = "did they optimize",
                    Explanation = "Sau 'Not only' đứng đầu câu, bắt buộc đảo trợ động từ 'did' lên trước chủ ngữ."
                },
                new Question
                {
                    Type = "mcq",
                    Prompt = "Under no circumstances ___ unverified data be cited in a peer-reviewed paper.",
                    OptionsJson = JsonSerializer.Serialize(new[] { "should", "mustn't", "need", "ought" }),
                    Answer = "should",
                    Explanation = "Cụm phủ định 'Under no circumstances' đi với đảo ngữ trợ động từ khẳng định 'should'."
                },
                new Question
                {
                    Type = "fill",
                    Prompt = "Seldom ___ we encounter such a comprehensive longitudinal study. (do/does)",
                    Answer = "do",
                    Explanation = "Chủ ngữ 'we' dùng trợ động từ 'do' trong cấu trúc đảo ngữ với 'Seldom'."
                }
            ]),
            (2, "Phản biện, điều kiện hỗn hợp & giả định thức", [
                new Question
                {
                    Type = "mcq",
                    Prompt = "It is imperative that every stakeholder ___ notified prior to deployment.",
                    OptionsJson = JsonSerializer.Serialize(new[] { "be", "is", "was", "being" }),
                    Answer = "be",
                    Explanation = "Cấu trúc giả định thức 'It is imperative that + S + V(nguyên thể không to)' -> dùng 'be'."
                },
                new Question
                {
                    Type = "mcq",
                    Prompt = "Were the committee to endorse this architecture, latency ___ substantially.",
                    OptionsJson = JsonSerializer.Serialize(new[] { "would decrease", "will decrease", "decreases", "has decreased" }),
                    Answer = "would decrease",
                    Explanation = "Đảo ngữ câu điều kiện loại 2 ('Were + S + to V') đi với mệnh đề chính 'would + V'."
                },
                new Question
                {
                    Type = "fill",
                    Prompt = "Had the anomaly been flagged earlier, the outage could have ___ avoided.",
                    Answer = "been",
                    Explanation = "Bị động điều kiện loại 3: 'could have been + V3/ed'."
                }
            ]),
            (3, "Từ vựng chuẩn xác & phong cách thuyết trình quốc tế", [
                new Question
                {
                    Type = "mcq",
                    Prompt = "The new framework aims to ___ bottlenecks across distributed microservices.",
                    OptionsJson = JsonSerializer.Serialize(new[] { "alleviate", "aggravate", "alienate", "allocate" }),
                    Answer = "alleviate",
                    Explanation = "'alleviate' nghĩa là làm giảm nhẹ vấn đề/điểm nghẽn."
                },
                new Question
                {
                    Type = "matching",
                    Prompt = "Ghép từ học thuật C1 với nghĩa tiếng Việt chính xác.",
                    PairsJson = "{\"empirical\":\"thực nghiệm\",\"mitigate\":\"giảm thiểu\",\"coherent\":\"mạch lạc\"}",
                    Answer = "{\"empirical\":\"thực nghiệm\",\"mitigate\":\"giảm thiểu\",\"coherent\":\"mạch lạc\"}",
                    Explanation = "empirical: thực nghiệm · mitigate: giảm thiểu · coherent: mạch lạc."
                },
                new Question
                {
                    Type = "order",
                    Prompt = "Sắp xếp thành câu mở đầu thuyết trình trang trọng.",
                    OptionsJson = JsonSerializer.Serialize(new[] { "data", "The", "supports", "empirical", "our", "hypothesis" }),
                    Answer = "The empirical data supports our hypothesis",
                    Explanation = "The empirical data supports our hypothesis: Dữ liệu thực nghiệm củng cố giả thuyết của chúng tôi."
                }
            ])
        };

        foreach (var (order, title, qs) in c1Lessons)
        {
            var lesson = new Lesson { Title = title, Order = order };
            lesson.Questions.AddRange(qs);
            c1Course.Lessons.Add(lesson);
        }

        db.Courses.Add(c1Course);
    }

    private static async Task EnsureAdvancedVocabularyAsync(AppDbContext db)
    {
        var advancedWords = new (string Word, string Topic, string Pos, string Ipa, string Def, string Ex, string Vi, string Cefr)[]
        {
            ("alleviate", "Academic", "verb", "/əˈliːvieɪt/", "Làm giảm nhẹ, xoa dịu vấn đề", "The new policy aims to alleviate rural poverty.", "Chính sách mới nhằm làm giảm nhẹ tình trạng nghèo ở nông thôn.", "C1"),
            ("ubiquitous", "Technology", "adjective", "/juːˈbɪkwɪtəs/", "Có mặt khắp nơi, phổ biến rộng rãi", "Smartphones have become ubiquitous in modern classrooms.", "Điện thoại thông minh đã trở nên phổ biến khắp nơi trong lớp học hiện đại.", "C1"),
            ("empirical", "Academic", "adjective", "/ɪmˈpɪrɪkəl/", "Dựa trên thực nghiệm, kinh nghiệm thực tế", "Their argument is supported by strong empirical evidence.", "Lập luận của họ được củng cố bởi bằng chứng thực nghiệm vững chắc.", "C1"),
            ("mitigate", "Business", "verb", "/ˈmɪtɪɡeɪt/", "Giảm thiểu rủi ro hoặc tác động xấu", "Automated testing helps mitigate deployment failures.", "Kiểm thử tự động giúp giảm thiểu rủi ro lỗi khi triển khai.", "C1"),
            ("coherent", "Academic", "adjective", "/kəʊˈhɪərənt/", "Mạch lạc, chặt chẽ, logic", "She presented a coherent strategy for market expansion.", "Cô ấy trình bày một chiến lược mạch lạc để mở rộng thị trường.", "C1"),
            ("pragmatic", "Business", "adjective", "/præɡˈmætɪk/", "Thực tế, thực dụng theo hướng hiệu quả", "We took a pragmatic approach to meet the project deadline.", "Chúng tôi áp dụng hướng tiếp cận thực tế để kịp hạn dự án.", "C1"),
            ("resilient", "Work", "adjective", "/rɪˈzɪliənt/", "Kiên cường, phục hồi nhanh sau khó khăn", "A resilient system continues operating during traffic spikes.", "Một hệ thống kiên cường vẫn vận hành ổn định khi lưu lượng tăng đột biến.", "C1"),
            ("unprecedented", "Society", "adjective", "/ʌnˈpresɪdentɪd/", "Chưa từng có tiền lệ", "AI tools are transforming education at an unprecedented pace.", "Công cụ AI đang thay đổi giáo dục với tốc độ chưa từng có tiền lệ.", "C1"),
            ("concise", "Communication", "adjective", "/kənˈsaɪs/", "Súc tích, ngắn gọn mà đủ ý", "Keep your executive summary clear and concise.", "Hãy giữ bản tóm tắt điều hành rõ ràng và súc tích.", "C1"),
            ("ambiguous", "Academic", "adjective", "/æmˈbɪɡjuəs/", "Mơ hồ, có thể hiểu theo nhiều nghĩa", "Avoid ambiguous requirements in software specifications.", "Tránh các yêu cầu mơ hồ trong tài liệu đặc tả phần mềm.", "C1"),
            ("scrutinize", "Academic", "verb", "/ˈskruːtənaɪz/", "Xem xét kỹ lưỡng, soi xét cẩn thận", "Auditors will scrutinize every financial transaction.", "Kiểm toán viên sẽ xem xét kỹ lưỡng mọi giao dịch tài chính.", "C2"),
            ("tenuous", "Academic", "adjective", "/ˈtenjuəs/", "Mong manh, thiếu thuyết phục", "The link between the two variables appears tenuous.", "Mối liên hệ giữa hai biến số có vẻ mong manh.", "C2")
        };

        var existing = (await db.VocabularyWords
            .AsNoTracking()
            .Select(w => w.Word.ToLower())
            .ToListAsync()).ToHashSet(StringComparer.Ordinal);

        foreach (var item in advancedWords)
        {
            if (existing.Contains(item.Word.ToLowerInvariant())) continue;
            db.VocabularyWords.Add(new VocabularyWord
            {
                Word = item.Word,
                Topic = item.Topic,
                PartOfSpeech = item.Pos,
                Ipa = item.Ipa,
                VietnameseDefinition = item.Def,
                EnglishExample = item.Ex,
                VietnameseTranslation = item.Vi,
                Cefr = item.Cefr
            });
        }
    }
}
