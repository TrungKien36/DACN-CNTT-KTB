using System.Text.Json;
using EnglishFun.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace EnglishFun.Web.Data;

public static class PracticeContentSeeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        var existingTitles = (await db.PracticeSets
                .AsNoTracking()
                .Select(s => s.Title)
                .ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var sets = new List<PracticeSet>();

        // 1. SET A1
        var setA1 = new PracticeSet
        {
            Title = "Luyện đề Thực chiến A1 - Đề số 01",
            Cefr = "A1",
            DurationMinutes = 15,
            Description = "Đề thi tự luyện kiểm tra kiến thức nền tảng: từ vựng đời sống, đại từ, thì hiện tại đơn và câu giao tiếp cơ bản."
        };

        var qA1 = new (string prompt, string[] options, string answer, string explanation)[]
        {
            (
                "Hello, what is your name? - ___ name is David.",
                ["My", "Your", "His", "Her"],
                "My",
                "Khi được hỏi 'what is your name?', câu trả lời dùng tính từ sở hữu 'My' (tên của tôi)."
            ),
            (
                "She ___ a student at Hanoi University.",
                ["is", "are", "am", "be"],
                "is",
                "Chủ ngữ ngôi thứ ba số ít 'She' đi với động từ to be 'is' ở hiện tại đơn."
            ),
            (
                "I usually get up ___ 6:00 AM every morning.",
                ["at", "in", "on", "for"],
                "at",
                "Giới từ 'at' được dùng trước mốc thời gian giờ giấc cụ thể (at 6:00 AM)."
            ),
            (
                "How many ___ are there in your classroom?",
                ["students", "student", "students'", "a student"],
                "students",
                "Cụm 'How many' luôn đi kèm với danh từ đếm được số nhiều (students)."
            ),
            (
                "They ___ have a car, so they ride bicycles to work.",
                ["don't", "doesn't", "not", "aren't"],
                "don't",
                "Chủ ngữ 'They' dùng trợ động từ phủ định 'don't' đi với động từ thường 'have'."
            ),
            (
                "Where is the library? - Turn left, it is ___ the post office.",
                ["next to", "between", "among", "in front"],
                "next to",
                "Cụm giới từ 'next to' nghĩa là 'bên cạnh' chỉ vị trí tương quan giữa 2 địa điểm."
            ),
            (
                "Can you pass ___ that pen on the desk, please?",
                ["me", "I", "my", "mine"],
                "me",
                "Đứng sau động từ 'pass' cần một đại từ tân ngữ 'me' (đưa cho tôi)."
            ),
            (
                "These apples are delicious, but ___ oranges over there are sour.",
                ["those", "this", "that", "these"],
                "those",
                "'Over there' chỉ vị trí ở xa và 'oranges' là danh từ số nhiều, nên dùng đại từ chỉ định 'those'."
            ),
            (
                "What does your father do? - He is ___ engineer.",
                ["an", "a", "the", "any"],
                "an",
                "Từ 'engineer' bắt đầu bằng nguyên âm /e/, do đó mạo từ bất định thích hợp là 'an'."
            ),
            (
                "We ___ to the cinema yesterday evening.",
                ["went", "go", "goes", "going"],
                "went",
                "'Yesterday evening' là dấu hiệu của thì quá khứ đơn, dùng dạng quá khứ 'went' của 'go'."
            ),
            (
                "Would you like ___ cup of tea?",
                ["a", "an", "some", "any"],
                "a",
                "'cup of tea' là danh từ đếm được số ít bắt đầu bằng phụ âm /k/, dùng mạo từ 'a' trong lời mời lịch sự."
            ),
            (
                "Why are you late? - Because the traffic ___ very heavy.",
                ["was", "were", "is", "are"],
                "was",
                "Kể lại sự việc đã xảy ra và danh từ không đếm được 'traffic' đi với to be quá khứ số ít 'was'."
            )
        };

        for (var i = 0; i < qA1.Length; i++)
        {
            var item = qA1[i];
            setA1.Questions.Add(new PracticeQuestion
            {
                Order = i + 1,
                Prompt = item.prompt,
                QuestionType = "mcq",
                OptionsJson = JsonSerializer.Serialize(item.options),
                CorrectAnswer = item.answer,
                Explanation = item.explanation
            });
        }
        sets.Add(setA1);

        // 2. SET B1
        var setB1 = new PracticeSet
        {
            Title = "Luyện đề Thực chiến B1 - Đề số 01",
            Cefr = "B1",
            DurationMinutes = 20,
            Description = "Đề thi kiểm tra khả năng sử dụng tiếng Anh độc lập: thì quá khứ, hiện tại hoàn thành, câu điều kiện loại 1 & 2, câu bị động và từ nối."
        };

        var qB1 = new (string prompt, string[] options, string answer, string explanation)[]
        {
            (
                "I have lived in this city ___ five years.",
                ["for", "since", "during", "from"],
                "for",
                "'five years' là một khoảng thời gian, đi với 'for' trong thì hiện tại hoàn thành."
            ),
            (
                "If it rains tomorrow, we ___ the outdoor picnic.",
                ["will cancel", "cancel", "would cancel", "cancelled"],
                "will cancel",
                "Câu điều kiện loại 1 diễn tả sự việc có thể xảy ra ở tương lai: If + HTĐ, S + will + V-nguyên thể."
            ),
            (
                "The new bridge ___ by the city council last year.",
                ["was built", "built", "is built", "has built"],
                "was built",
                "Chủ ngữ 'The new bridge' chịu tác động và sự việc xảy ra 'last year', dùng thể bị động quá khứ đơn 'was built'."
            ),
            (
                "While we ___ dinner, someone knocked on the front door.",
                ["were having", "had", "have had", "was having"],
                "were having",
                "Hành động đang diễn ra trong quá khứ dùng thì quá khứ tiếp diễn (we were having), hành động xen vào dùng quá khứ đơn."
            ),
            (
                "She is really interested ___ learning graphic design.",
                ["in", "on", "with", "about"],
                "in",
                "Cụm tính từ cố định: 'interested in + V-ing/Noun' nghĩa là quan tâm, thích thú điều gì."
            ),
            (
                "If I had more free time, I ___ a new instrument.",
                ["would learn", "will learn", "learn", "had learned"],
                "would learn",
                "Câu điều kiện loại 2 giả định điều trái thực tế ở hiện tại: If + QKĐ, S + would + V-nguyên thể."
            ),
            (
                "Although he was very tired, he ___ finishing his project.",
                ["kept", "stopped", "avoided", "delayed"],
                "kept",
                "Cấu trúc 'keep + V-ing' mang nghĩa tiếp tục làm gì. 'Although' thể hiện sự tương phản: dù mệt nhưng vẫn tiếp tục."
            ),
            (
                "You ___ wear a helmet when riding a motorbike in Vietnam.",
                ["must", "might", "could", "would"],
                "must",
                "Động từ khuyết thiếu 'must' diễn tả quy định pháp luật bắt buộc."
            ),
            (
                "The person ___ interviewed me yesterday was very friendly.",
                ["who", "which", "whose", "what"],
                "who",
                "Đại từ quan hệ 'who' thay thế cho danh từ chỉ người 'The person' làm chủ ngữ cho mệnh đề quan hệ."
            ),
            (
                "We had better leave now, ___ we might miss the last train.",
                ["or", "so", "but", "because"],
                "or",
                "Liên từ 'or' mang nghĩa 'nếu không thì' đưa ra cảnh báo về hệ quả tiêu cực."
            ),
            (
                "Have you ever ___ to Singapore on vacation?",
                ["been", "gone", "went", "visit"],
                "been",
                "Cấu trúc 'Have you ever been to + địa điểm' hỏi về trải nghiệm từng đến rồi trở về."
            ),
            (
                "She asked me where I ___ my winter jacket.",
                ["had bought", "buy", "will buy", "am buying"],
                "had bought",
                "Trong câu tường thuật gián tiếp, hành động mua áo xảy ra trước lúc hỏi nên lùi thì về quá khứ hoàn thành (had bought)."
            )
        };

        for (var i = 0; i < qB1.Length; i++)
        {
            var item = qB1[i];
            setB1.Questions.Add(new PracticeQuestion
            {
                Order = i + 1,
                Prompt = item.prompt,
                QuestionType = "mcq",
                OptionsJson = JsonSerializer.Serialize(item.options),
                CorrectAnswer = item.answer,
                Explanation = item.explanation
            });
        }
        sets.Add(setB1);

        // 3. SET B2
        var setB2 = new PracticeSet
        {
            Title = "Luyện đề Thực chiến B2 - Đề số 01",
            Cefr = "B2",
            DurationMinutes = 25,
            Description = "Đề thi nâng cao đánh giá năng lực ngôn ngữ học thuật và công sở: đảo ngữ, câu điều kiện hỗn hợp, phân từ hoàn thành và mệnh đề quan hệ rút gọn."
        };

        var qB2 = new (string prompt, string[] options, string answer, string explanation)[]
        {
            (
                "Not only ___ the quarterly targets, but she also secured a major contract.",
                ["did she exceed", "she exceeded", "she has exceeded", "she exceeds"],
                "did she exceed",
                "Cấu trúc đảo ngữ với cụm phủ định đầu câu 'Not only': Not only + trợ động từ + S + V."
            ),
            (
                "Had we known about the schedule change, we ___ our tickets earlier.",
                ["would have booked", "will book", "booked", "had booked"],
                "would have booked",
                "Đảo ngữ câu điều kiện loại 3 (Had we known...), mệnh đề chính dùng S + would have + V3/ed."
            ),
            (
                "The contract, ___ by both legal teams, was signed on Friday.",
                ["drafted", "drafting", "drafts", "having draft"],
                "drafted",
                "Mệnh đề quan hệ rút gọn ở thể bị động dùng quá khứ phân từ (V3/ed): 'which was drafted' -> 'drafted'."
            ),
            (
                "Hardly had the meeting started ___ the power went out.",
                ["when", "than", "then", "that"],
                "when",
                "Cấu trúc đảo ngữ chỉ hành động vừa mới xảy ra thì hành động khác ập đến: 'Hardly had + S + V3 when + S + V-ed'."
            ),
            (
                "It is vital that all team members ___ notified of the policy update.",
                ["be", "are", "were", "have been"],
                "be",
                "Cấu trúc giả định thức (Subjunctive) sau tính từ quan trọng: 'It is vital that + S + (should) be + V3/ed'."
            ),
            (
                "She succeeded in the competitive interview ___ lacking extensive experience.",
                ["despite", "although", "however", "whereas"],
                "despite",
                "'lacking extensive experience' là một V-ing phrase (danh động từ), đi sau giới từ chỉ sự nhượng bộ 'despite'."
            ),
            (
                "By the time the keynote begins, the delegates ___ their registration.",
                ["will have completed", "completed", "will complete", "are completing"],
                "will have completed",
                "'By the time + hiện tại đơn' diễn tả hành động sẽ hoàn tất trước một mốc trong tương lai, dùng thì tương lai hoàn thành."
            ),
            (
                "The proposal was approved ___ the high estimated expenses.",
                ["notwithstanding", "although", "even though", "whereas"],
                "notwithstanding",
                "'notwithstanding' là giới từ trang trọng mang nghĩa 'mặc dù / bất kể', đi kèm danh từ 'the high estimated expenses'."
            ),
            (
                "Rarely ___ such dedication and professionalism in a junior developer.",
                ["have I seen", "I have seen", "I saw", "do I saw"],
                "have I seen",
                "Đảo ngữ với phó từ tần suất phủ định 'Rarely' đứng đầu câu: Rarely + have/has + S + V3/ed."
            ),
            (
                "Were the market conditions to deteriorate, the company ___ its contingency plan.",
                ["would activate", "will activate", "activates", "activated"],
                "would activate",
                "Đảo ngữ câu điều kiện loại 2: 'Were + S + to-V', mệnh đề chính dùng 'would + V-nguyên thể'."
            ),
            (
                "The manager objected ___ the deadline without consulting the client.",
                ["to postponing", "postponing", "to postpone", "postpone"],
                "to postponing",
                "Cấu trúc cố định: 'object to + V-ing/Noun' mang nghĩa phản đối việc gì (to ở đây là giới từ)."
            ),
            (
                "Having ___ the preliminary research, they proceeded to the testing phase.",
                ["concluded", "conclude", "concluding", "conclusion"],
                "concluded",
                "Phân từ hoàn thành 'Having + V3/ed' nhấn mạnh một hành động đã kết thúc trước khi hành động tiếp theo diễn ra."
            )
        };

        for (var i = 0; i < qB2.Length; i++)
        {
            var item = qB2[i];
            setB2.Questions.Add(new PracticeQuestion
            {
                Order = i + 1,
                Prompt = item.prompt,
                QuestionType = "mcq",
                OptionsJson = JsonSerializer.Serialize(item.options),
                CorrectAnswer = item.answer,
                Explanation = item.explanation
            });
        }
        sets.Add(setB2);

        // 4. TOEIC Reading & Grammar (Mô phỏng chuẩn ETS 2024) - Đề 01 (B1)
        var toeic2024 = new PracticeSet
        {
            Title = "TOEIC Reading & Grammar (Mô phỏng chuẩn ETS 2024) - Đề 01",
            Cefr = "B1",
            DurationMinutes = 25,
            Description = "Bộ đề tự biên soạn mô phỏng cấu trúc TOEIC Part 5–6 (ngữ pháp công sở, từ loại, giới từ, liên từ và email/thông báo ngắn)."
        };
        AddQuestions(toeic2024,
        [
            (
                "[Part 5] All expense reports must be submitted to the finance department ___ the fifth business day of each month.",
                ["by", "until", "during", "since"],
                "by",
                "'by + mốc thời gian' chỉ hạn chót hoàn thành hành động (trước hoặc muộn nhất vào ngày làm việc thứ năm hàng tháng). 'until' nhấn mạnh trạng thái kéo dài liên tục."
            ),
            (
                "[Part 5] Ms. Rivera delivered an ___ presentation that persuaded the board to approve the expansion budget.",
                ["impress", "impressed", "impressive", "impressively"],
                "impressive",
                "Trước danh từ 'presentation' và sau mạo từ 'an' cần một tính từ chủ động mô tả tính chất của bài thuyết trình: 'impressive' (ấn tượng)."
            ),
            (
                "[Part 5] The newly hired technicians will undergo a two-week ___ session before servicing customer equipment.",
                ["training", "trained", "trainer", "trains"],
                "training",
                "Cụm danh từ thông dụng trong môi trường công sở là 'training session' (buổi đào tạo)."
            ),
            (
                "[Part 5] Please review the attached invoice carefully and let us know ___ any discrepancies appear.",
                ["if", "despite", "unless", "whereas"],
                "if",
                "Liên từ 'if' (nếu) nối mệnh đề điều kiện phù hợp về nghĩa: hãy báo cho chúng tôi nếu phát hiện bất kỳ sai lệch nào."
            ),
            (
                "[Part 5] Because the main conference hall is being renovated, the seminar has been ___ to Room 402.",
                ["relocated", "repaired", "replaced", "resigned"],
                "relocated",
                "'relocate' (chuyển địa điểm) phù hợp ngữ cảnh hội trường chính đang sửa chữa nên hội thảo được chuyển sang phòng 402."
            ),
            (
                "[Part 5] Our supplier promised that the replacement parts would arrive ___ than originally scheduled.",
                ["early", "earlier", "earliest", "early on"],
                "earlier",
                "Có từ 'than' nên phải dùng dạng so sánh hơn của trạng từ 'early' là 'earlier' (sớm hơn dự kiến)."
            ),
            (
                "[Part 5] Mr. Sato thanked the entire support team for their ___ during the peak holiday season.",
                ["dedicate", "dedicated", "dedication", "dedicatory"],
                "dedication",
                "Sau tính từ sở hữu 'their' cần một danh từ: 'dedication' (sự tận tâm, cống hiến)."
            ),
            (
                "[Part 5] Guests wishing to park in the underground garage should display their validation ticket ___ on the dashboard.",
                ["clear", "clarity", "clearly", "cleared"],
                "clearly",
                "Cần trạng từ 'clearly' (một cách rõ ràng) để bổ nghĩa cho động từ 'display' (đặt/trưng bày)."
            ),
            (
                "[Part 5] Neither the branch manager ___ the assistant supervisors were available to sign the delivery receipt.",
                ["or", "nor", "and", "but"],
                "nor",
                "Cấu trúc tương quan cố định 'neither ... nor ...' (không ... cũng không ...)."
            ),
            (
                "[Part 5] Customers who place orders exceeding $150 are eligible ___ complimentary express shipping.",
                ["to", "with", "for", "at"],
                "for",
                "Cụm tính từ cố định: 'be eligible for + danh từ' (đủ điều kiện hưởng ưu đãi gì)."
            ),
            (
                "[Part 6 - Email nội bộ]\nSubject: Software Maintenance\n\nDear Staff,\nOur internal scheduling platform will be offline this Saturday from 10:00 P.M. to 2:00 A.M. for security updates. ___ this window, employees will not be able to submit leave requests online. Please record urgent changes with your team leader by Friday afternoon.\n\nChoose the best word to fill the blank:",
                ["During", "Between", "Among", "Across"],
                "During",
                "'During + khoảng thời gian' (trong suốt khung giờ bảo trì này) phù hợp nhất về ngữ pháp và ngữ nghĩa."
            ),
            (
                "[Part 6 - Email nội bộ]\nSubject: Software Maintenance\n\nDear Staff,\nOur internal scheduling platform will be offline this Saturday from 10:00 P.M. to 2:00 A.M. for security updates. Employees will not be able to submit leave requests online. Please record urgent changes with your team leader by Friday afternoon.\n\nWhat are employees asked to do for urgent schedule changes?",
                [
                    "Send an email after 2:00 A.M. on Sunday",
                    "Report them to their team leader by Friday afternoon",
                    "Install the security update on their laptops",
                    "Cancel all planned leave for the next month"
                ],
                "Report them to their team leader by Friday afternoon",
                "Câu cuối nêu rõ: 'Please record urgent changes with your team leader by Friday afternoon' (ghi nhận thay đổi khẩn cấp với trưởng nhóm trước chiều thứ Sáu)."
            )
        ]);
        sets.Add(toeic2024);

        // 5. TOEIC Reading & Grammar (Mô phỏng chuẩn ETS 2025) - Đề 02 (B2)
        var toeic2025 = new PracticeSet
        {
            Title = "TOEIC Reading & Grammar (Mô phỏng chuẩn ETS 2025) - Đề 02",
            Cefr = "B2",
            DurationMinutes = 25,
            Description = "Bộ đề tự biên soạn mô phỏng cấu trúc TOEIC Part 5–6–7 nâng cao (hợp đồng, nhân sự, logistics, mệnh đề rút gọn và suy luận đoạn đọc ngắn)."
        };
        AddQuestions(toeic2025,
        [
            (
                "[Part 5] ___ the regional transit strike, the logistics coordinator arranged an alternative freight route overnight.",
                ["Although", "Even though", "Notwithstanding", "Unless"],
                "Notwithstanding",
                "Sau chỗ trống là cụm danh từ 'the regional transit strike' (không phải mệnh đề), nên cần giới từ mang nghĩa tương phản 'Notwithstanding' (mặc dù/bất chấp)."
            ),
            (
                "[Part 5] All terms outlined in the revised vendor agreement remain ___ until both legal departments issue written amendments.",
                ["binding", "bind", "binder", "boundlessly"],
                "binding",
                "Sau linking verb 'remain' cần tính từ. 'binding' mang nghĩa 'có tính ràng buộc pháp lý' (remain binding)."
            ),
            (
                "[Part 5] ___ with the previous fiscal quarter, operating expenses in the second quarter declined by nearly eight percent.",
                ["Comparing", "Compared", "Comparison", "To compare"],
                "Compared",
                "Mệnh đề phân từ bị động rút gọn: 'Compared with...' (Khi được so sánh với quý tài chính trước...)."
            ),
            (
                "[Part 5] Had the quality assurance team detected the firmware defect earlier, the product launch ___ delayed.",
                ["would not be", "will not be", "would not have been", "had not been"],
                "would not have been",
                "Đảo ngữ câu điều kiện loại 3: 'Had + S + V3, S + would (not) have + V3' (sự việc trái ngược với quá khứ)."
            ),
            (
                "[Part 5] The hiring committee requested that every shortlisted candidate ___ a portfolio containing three recent case studies.",
                ["submits", "submitted", "submit", "is submitting"],
                "submit",
                "Cấu trúc giả định (subjunctive) sau 'request that + S + V nguyên thể không to': 'submit'."
            ),
            (
                "[Part 5] Due to fluctuating raw material costs, the manufacturer reserves the right to ___ unit prices with thirty days' notice.",
                ["adjust", "adhere", "appoint", "accommodate"],
                "adjust",
                "'adjust unit prices' (điều chỉnh đơn giá) là collocation chính xác trong hợp đồng thương mại."
            ),
            (
                "[Part 5] The annual compliance audit was completed smoothly, largely ___ the meticulous record-keeping of the accounting staff.",
                ["owing to", "in spite of", "as long as", "so that"],
                "owing to",
                "'owing to + cụm danh từ' mang nghĩa 'nhờ vào / do bởi', giải thích nguyên nhân cuộc kiểm toán hoàn tất suôn sẻ."
            ),
            (
                "[Part 5] Under no circumstances ___ confidential client credentials be shared over unsecured messaging applications.",
                ["should", "they should", "are", "must not"],
                "should",
                "Cụm phủ định đứng đầu câu 'Under no circumstances' bắt buộc đảo trợ động từ lên trước chủ ngữ: 'should confidential client credentials be shared'."
            ),
            (
                "[Part 5] The procurement officer will finalize the contract once the supplier provides ___ proof of liability insurance.",
                ["valid", "validity", "validly", "validate"],
                "valid",
                "Cần tính từ 'valid' (hợp lệ) bổ nghĩa cho danh từ không đếm được 'proof'."
            ),
            (
                "[Part 6 - Thông báo nhân sự]\nTo: Regional Sales Managers\nFrom: Human Resources\n\nStarting next quarter, performance evaluations will incorporate client-retention metrics alongside total revenue targets. This adjustment aims to reward sustainable relationship building rather than short-term discounting. Managers should schedule individual briefing sessions with their teams prior to July 15.\n\nWhy is the company revising its performance evaluation criteria?",
                [
                    "To eliminate individual briefing sessions for sales staff",
                    "To encourage long-term client relationships instead of short-term discounts",
                    "To replace total revenue targets with quarterly training hours",
                    "To reduce the number of regional sales offices"
                ],
                "To encourage long-term client relationships instead of short-term discounts",
                "Đoạn văn nêu rõ: 'This adjustment aims to reward sustainable relationship building rather than short-term discounting.'"
            ),
            (
                "[Part 7 - Thông báo giao nhận]\nNorthbridge Logistics Memo:\nShipment #NB-842 is currently clearing customs at the Haiphong terminal. Once cleared, the pallets will be transported directly to the Bac Ninh warehouse by refrigerated truck. Consignees requesting weekend unloading must notify dispatch no later than Thursday at 4:00 P.M.; otherwise, delivery will occur on Monday morning.\n\nWhat can be inferred about Shipment #NB-842?",
                [
                    "It contains items that require temperature-controlled transport.",
                    "It has already been unloaded at the Bac Ninh warehouse.",
                    "It cannot be delivered on Mondays under any circumstances.",
                    "It bypassed customs inspection at Haiphong."
                ],
                "It contains items that require temperature-controlled transport.",
                "Thông báo ghi rõ kiện hàng được vận chuyển bằng 'refrigerated truck' (xe tải đông lạnh), từ đó suy ra hàng hóa cần kiểm soát nhiệt độ."
            ),
            (
                "[Part 7 - Thông báo giao nhận]\nNorthbridge Logistics Memo:\nShipment #NB-842 is currently clearing customs at the Haiphong terminal. Once cleared, the pallets will be transported directly to the Bac Ninh warehouse by refrigerated truck. Consignees requesting weekend unloading must notify dispatch no later than Thursday at 4:00 P.M.; otherwise, delivery will occur on Monday morning.\n\nWhat happens if a consignee calls dispatch on Friday morning to request Saturday unloading?",
                [
                    "The truck arrives Saturday with no extra notice needed.",
                    "The shipment is returned to the Haiphong terminal.",
                    "The delivery will be scheduled for Monday morning instead.",
                    "Customs clearance is cancelled automatically."
                ],
                "The delivery will be scheduled for Monday morning instead.",
                "Hạn chót yêu cầu dỡ hàng cuối tuần là 4:00 chiều thứ Năm; gọi vào sáng thứ Sáu là quá hạn nên hàng sẽ được giao vào sáng thứ Hai."
            )
        ]);
        sets.Add(toeic2025);

        // 6. IELTS Academic Reading & Use of English (Mô phỏng chuẩn Cambridge 18) - Đề 01 (B2)
        var ielts18 = new PracticeSet
        {
            Title = "IELTS Academic Reading & Use of English (Mô phỏng chuẩn Cambridge 18) - Đề 01",
            Cefr = "B2",
            DurationMinutes = 30,
            Description = "Bộ đề tự biên soạn mô phỏng phong cách IELTS Academic (từ vựng học thuật, đọc hiểu đoạn ngắn, True/False/Not Given và suy luận ý chính)."
        };
        AddQuestions(ielts18,
        [
            (
                "[Academic Vocabulary] Urban planners increasingly rely on permeable pavements to ___ stormwater runoff during intense rainfall.",
                ["mitigate", "escalate", "neglect", "provoke"],
                "mitigate",
                "'mitigate' (giảm nhẹ, hạn chế tác động xấu) phù hợp ngữ cảnh giảm lượng nước mưa chảy tràn trong đô thị."
            ),
            (
                "[Academic Vocabulary] Although the initial findings appeared promising, the researchers warned that the sample size was too small to draw ___ conclusions.",
                ["definitive", "fragile", "accidental", "temporary"],
                "definitive",
                "'draw definitive conclusions' (rút ra kết luận chắc chắn, cuối cùng) là cụm từ học thuật chuẩn."
            ),
            (
                "[Academic Vocabulary] The shift toward remote employment has had a ___ impact on commercial real estate demand in city centers.",
                ["profound", "trivial", "fluent", "edible"],
                "profound",
                "'a profound impact' (tác động sâu sắc, rõ rệt) dùng trong văn phong học thuật."
            ),
            (
                "[Academic Grammar] Renewable energy capacity expanded rapidly last decade, ___ battery storage technology lagged behind for several years.",
                ["whereas", "therefore", "moreover", "likewise"],
                "whereas",
                "'whereas' (trong khi đó) thể hiện sự đối lập giữa hai mệnh đề: công suất năng lượng tái tạo tăng nhanh còn công nghệ lưu trữ pin phát triển chậm hơn."
            ),
            (
                "[Academic Grammar] It is widely acknowledged that early exposure to diverse reading materials ___ critical thinking skills in adolescents.",
                ["fosters", "fostering", "fostered by", "to foster"],
                "fosters",
                "Chủ ngữ của mệnh đề 'that' là cụm danh từ số ít 'early exposure', nên động từ chính chia ở hiện tại đơn số ít: 'fosters' (nuôi dưỡng, thúc đẩy)."
            ),
            (
                "[Academic Grammar] The museum preserved the fragile manuscripts by storing them in climate-controlled vaults, ___ prevented mold growth.",
                ["which", "that", "where", "whose"],
                "which",
                "Đại từ quan hệ không xác định sau dấu phẩy 'which' thay thế cho toàn bộ mệnh đề đứng trước (việc bảo quản trong hầm kiểm soát khí hậu)."
            ),
            (
                "[Reading Passage - Urban Trees]\nCities that expand street-tree canopies often record lower summer surface temperatures and reduced demand for residential air conditioning. However, arborists emphasize that planting saplings alone is insufficient: without adequate soil volume and routine irrigation during the first three years, up to forty percent of newly planted urban trees fail to reach maturity.\n\nChoose the best heading for this paragraph:",
                [
                    "Why street trees cannot survive in modern cities",
                    "The benefits of urban trees and the conditions required for survival",
                    "How air conditioning manufacturers design cooler buildings",
                    "A history of municipal irrigation laws"
                ],
                "The benefits of urban trees and the conditions required for survival",
                "Đoạn văn nêu cả lợi ích (hạ nhiệt, giảm nhu cầu điều hòa) lẫn điều kiện sống còn (thể tích đất đủ rộng và tưới tiêu định kỳ trong 3 năm đầu)."
            ),
            (
                "[Reading Passage - Urban Trees]\nCities that expand street-tree canopies often record lower summer surface temperatures and reduced demand for residential air conditioning. However, arborists emphasize that planting saplings alone is insufficient: without adequate soil volume and routine irrigation during the first three years, up to forty percent of newly planted urban trees fail to reach maturity.\n\nStatement: Nearly all newly planted urban trees reach maturity even without regular watering.\nChoose TRUE, FALSE, or NOT GIVEN:",
                ["TRUE", "FALSE", "NOT GIVEN", "Cannot be classified"],
                "FALSE",
                "Đoạn văn mâu thuẫn trực tiếp với nhận định: nếu thiếu đất và tưới tiêu trong 3 năm đầu, tới 40% cây mới trồng không đạt độ trưởng thành."
            ),
            (
                "[Reading Passage - Urban Trees]\nCities that expand street-tree canopies often record lower summer surface temperatures and reduced demand for residential air conditioning. However, arborists emphasize that planting saplings alone is insufficient: without adequate soil volume and routine irrigation during the first three years, up to forty percent of newly planted urban trees fail to reach maturity.\n\nStatement: Maple trees absorb more heat than oak trees during hot summers.\nChoose TRUE, FALSE, or NOT GIVEN:",
                ["TRUE", "FALSE", "NOT GIVEN", "Cannot be classified"],
                "NOT GIVEN",
                "Đoạn văn hoàn toàn không so sánh hay đề cập đến cây phong (maple) và cây sồi (oak)."
            ),
            (
                "[Reading Passage - Coral Resilience]\nRecent marine surveys reveal that certain coral colonies exposed to periodic warm currents exhibit greater thermal tolerance than neighboring reefs in consistently cool waters. Scientists caution, however, that such natural adaptation may still be outpaced if average ocean temperatures continue climbing at the projected rate.\n\nWhat is the author's tone regarding coral adaptation?",
                [
                    "Cautiously observant — noting resilience while warning of limits",
                    "Completely dismissive of scientific surveys",
                    "Overly optimistic that warming poses no threat",
                    "Indifferent to marine ecosystems"
                ],
                "Cautiously observant — noting resilience while warning of limits",
                "Tác giả vừa ghi nhận khả năng thích nghi nhiệt của một số rạn san hô, vừa cảnh báo rằng tốc độ thích nghi có thể không theo kịp tốc độ ấm lên của đại dương."
            ),
            (
                "[Academic Vocabulary] In the passage above, the word 'outpaced' is closest in meaning to:",
                ["exceeded in speed", "preserved indefinitely", "measured accurately", "reversed suddenly"],
                "exceeded in speed",
                "'be outpaced by' nghĩa là bị vượt mặt về tốc độ, không đuổi kịp."
            ),
            (
                "[Reading Passage - Coral Resilience]\nRecent marine surveys reveal that certain coral colonies exposed to periodic warm currents exhibit greater thermal tolerance than neighboring reefs in consistently cool waters. Scientists caution, however, that such natural adaptation may still be outpaced if average ocean temperatures continue climbing at the projected rate.\n\nWhich coral colonies showed higher tolerance to heat?",
                [
                    "Those grown exclusively in indoor laboratories",
                    "Those living in consistently cold deep-sea trenches",
                    "Those periodically exposed to warm currents",
                    "Those unaffected by ocean temperatures"
                ],
                "Those periodically exposed to warm currents",
                "Câu đầu ghi rõ: 'certain coral colonies exposed to periodic warm currents exhibit greater thermal tolerance'."
            )
        ]);
        sets.Add(ielts18);

        // 7. IELTS Academic Reading & Use of English (Mô phỏng chuẩn Cambridge 19) - Đề 02 (C1)
        var ielts19 = new PracticeSet
        {
            Title = "IELTS Academic Reading & Use of English (Mô phỏng chuẩn Cambridge 19) - Đề 02",
            Cefr = "C1",
            DurationMinutes = 35,
            Description = "Bộ đề tự biên soạn mô phỏng phong cách IELTS Academic nâng cao (đảo ngữ C1, sắc thái từ vựng học thuật, quan điểm tác giả và suy luận đoạn văn chuyên sâu)."
        };
        AddQuestions(ielts19,
        [
            (
                "[C1 Structure] Not until the archival correspondence was digitized ___ historians recognize the extent of the cross-border trade network.",
                ["did", "have", "were", "do"],
                "did",
                "Cấu trúc đảo ngữ với 'Not until + mệnh đề quá khứ đơn' đứng đầu câu: mệnh đề chính phải đảo trợ động từ quá khứ 'did' lên trước chủ ngữ 'historians'."
            ),
            (
                "[C1 Structure] Scarcely ___ the committee released the interim policy draft when several industry associations raised procedural objections.",
                ["had", "has", "was", "did"],
                "had",
                "Cấu trúc đảo ngữ cố định 'Scarcely + had + S + V3 ... when + S + V2' (vừa mới ... thì ...)."
            ),
            (
                "[C1 Vocabulary] Although the commentator's argument was rhetorically compelling, its empirical foundation remained remarkably ___.",
                ["tenuous", "robust", "lucid", "exhaustive"],
                "tenuous",
                "Cấu trúc tương phản 'Although' đối lập giữa 'lập luận thuyết phục về mặt hùng biện' với 'nền tảng thực nghiệm yếu ớt, mong manh' ('tenuous')."
            ),
            (
                "[C1 Vocabulary] The regulatory framework was intentionally drafted to allow agencies sufficient ___ to respond to unforeseen technological disruptions.",
                ["discretion", "redundancy", "inertia", "hostility"],
                "discretion",
                "'sufficient discretion' (quyền tự quyết / sự linh hoạt trong phạm vi cho phép) là thuật ngữ học thuật chính xác trong chính sách công."
            ),
            (
                "[C1 Vocabulary] Skeptics argued that the pilot program's success in a single affluent district could not easily be ___ nationwide.",
                ["replicated", "diminished", "obscured", "relinquished"],
                "replicated",
                "'replicate' (tái lập, nhân rộng kết quả ở bối cảnh khác) phù hợp ngữ cảnh nhân rộng chương trình thí điểm trên toàn quốc."
            ),
            (
                "[C1 Cohesion] The initial survey relied heavily on self-reported commuting times; ___, the analysts cross-checked respondents' estimates against GPS logs.",
                ["consequently", "nonetheless", "conversely", "incidentally"],
                "consequently",
                "'consequently' (do đó, hệ quả là) nối hợp lý giữa việc dữ liệu ban đầu dựa trên tự khai báo và việc nhóm phân tích đối chiếu chéo với nhật ký GPS."
            ),
            (
                "[Academic Passage - Algorithmic Curation]\nDigital platforms frequently justify recommendation algorithms on the grounds that they reduce cognitive overload by filtering irrelevant content. Yet media theorists contend that this convenience carries a subtle epistemic cost: when algorithms optimize primarily for prior engagement, users encounter fewer perspectives that challenge established assumptions, gradually reinforcing ideological echo chambers even in the absence of overt censorship.\n\nWhat is the 'subtle epistemic cost' described by media theorists?",
                [
                    "Higher electricity bills caused by server cooling systems",
                    "Reduced exposure to viewpoints that challenge existing beliefs",
                    "Mandatory government licensing of every online journalist",
                    "Slower download speeds on older mobile devices"
                ],
                "Reduced exposure to viewpoints that challenge existing beliefs",
                "Sau dấu hai chấm giải thích rõ: người dùng ít tiếp xúc với các quan điểm thách thức giả định sẵn có, dần củng cố hiệu ứng buồng vang (echo chambers)."
            ),
            (
                "[Academic Passage - Algorithmic Curation]\nDigital platforms frequently justify recommendation algorithms on the grounds that they reduce cognitive overload by filtering irrelevant content. Yet media theorists contend that this convenience carries a subtle epistemic cost: when algorithms optimize primarily for prior engagement, users encounter fewer perspectives that challenge established assumptions, gradually reinforcing ideological echo chambers even in the absence of overt censorship.\n\nStatement: According to the passage, ideological echo chambers only arise when governments impose direct censorship.\nChoose YES, NO, or NOT GIVEN:",
                ["YES", "NO", "NOT GIVEN", "Cannot be classified"],
                "NO",
                "Tác giả khẳng định buồng vang vẫn hình thành 'even in the absence of overt censorship' (ngay cả khi không có sự kiểm duyệt công khai), nên nhận định 'chỉ khi chính phủ kiểm duyệt' là SAI (NO)."
            ),
            (
                "[Academic Passage - Algorithmic Curation]\nDigital platforms frequently justify recommendation algorithms on the grounds that they reduce cognitive overload by filtering irrelevant content. Yet media theorists contend that this convenience carries a subtle epistemic cost: when algorithms optimize primarily for prior engagement, users encounter fewer perspectives that challenge established assumptions, gradually reinforcing ideological echo chambers even in the absence of overt censorship.\n\nWhich claim best reflects the relationship between the two sentences?",
                [
                    "The second sentence contrasts a stated benefit with an unintended drawback.",
                    "The second sentence repeats the exact same point as the first in simpler terms.",
                    "The second sentence provides historical dates supporting the first sentence.",
                    "The second sentence rejects the existence of recommendation algorithms."
                ],
                "The second sentence contrasts a stated benefit with an unintended drawback.",
                "Từ nối 'Yet' mở ra sự đối lập giữa lợi ích được nền tảng nêu (giảm quá tải nhận thức) và mặt trái ngoài ý muốn (hạn chế góc nhìn đa chiều)."
            ),
            (
                "[Academic Passage - Circadian Lighting]\nWhile daylight-mimicking office lighting has been marketed as a straightforward productivity enhancer, longitudinal workplace studies present a more nuanced picture. Employees assigned to dynamic lighting reported modest improvements in afternoon alertness, yet objective task-output metrics varied substantially depending on job autonomy, ambient noise, and individual sleep schedules outside the workplace.\n\nWhy does the writer describe the research picture as 'more nuanced'?",
                [
                    "Because measurable output depended on several factors beyond lighting alone",
                    "Because dynamic lighting eliminated every workplace noise complaint",
                    "Because all employees experienced identical gains in productivity",
                    "Because longitudinal studies were strictly banned in modern offices"
                ],
                "Because measurable output depended on several factors beyond lighting alone",
                "Đoạn văn nêu dù sự tỉnh táo buổi chiều tăng nhẹ, năng suất thực tế lại phụ thuộc nhiều vào quyền tự chủ công việc, tiếng ồn và giấc ngủ cá nhân."
            ),
            (
                "[Academic Passage - Circadian Lighting]\nWhile daylight-mimicking office lighting has been marketed as a straightforward productivity enhancer, longitudinal workplace studies present a more nuanced picture. Employees assigned to dynamic lighting reported modest improvements in afternoon alertness, yet objective task-output metrics varied substantially depending on job autonomy, ambient noise, and individual sleep schedules outside the workplace.\n\nWhich inference is best supported by the passage?",
                [
                    "Lighting upgrades alone rarely guarantee uniform productivity gains across all workers.",
                    "Office lighting makes employees fall asleep faster in the afternoon.",
                    "Ambient noise has zero connection to workplace performance.",
                    "Personal sleep habits are irrelevant to daytime alertness."
                ],
                "Lighting upgrades alone rarely guarantee uniform productivity gains across all workers.",
                "Dữ liệu biến thiên mạnh theo nhiều yếu tố khác nhau cho thấy chỉ nâng cấp hệ thống đèn thì khó đảm bảo tăng năng suất đồng đều cho mọi nhân viên."
            ),
            (
                "[C1 Structure] ___ carefully the experimental protocol is calibrated, minor measurement drift remains unavoidable over prolonged observation cycles.",
                ["However", "Whatever", "Despite", "Although"],
                "However",
                "Cấu trúc nhượng bộ C1: 'However + adj/adv + S + V' (Dù quy trình thí nghiệm được hiệu chuẩn cẩn thận đến đâu...)."
            )
        ]);
        sets.Add(ielts19);

        var missingSets = sets.Where(s => !existingTitles.Contains(s.Title)).ToList();
        if (missingSets.Count == 0)
        {
            return;
        }

        db.PracticeSets.AddRange(missingSets);
        await db.SaveChangesAsync();
    }

    private static void AddQuestions(
        PracticeSet set,
        (string prompt, string[] options, string answer, string explanation)[] items)
    {
        for (var i = 0; i < items.Length; i++)
        {
            var item = items[i];
            set.Questions.Add(new PracticeQuestion
            {
                Order = i + 1,
                Prompt = item.prompt,
                QuestionType = "mcq",
                OptionsJson = JsonSerializer.Serialize(item.options),
                CorrectAnswer = item.answer,
                Explanation = item.explanation
            });
        }
    }
}
