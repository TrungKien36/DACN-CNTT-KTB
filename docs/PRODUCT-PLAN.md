# EnglishFun — kế hoạch phát triển sản phẩm (đợt mới)

Mục tiêu: sản phẩm tự học tiếng Anh bằng ASP.NET Core MVC, bố cục rõ để kiểm tra bằng Visual Studio. Tham khảo cách tổ chức lộ trình, thẻ khóa, từ vựng, ngữ pháp, ôn tập, luyện đề trên [Nhai TOPIK](https://nhaitopik.com/), không sao chép thương hiệu hay nội dung.

Người dùng đã cho phép Gemini 3.8 Flash (High) thay model 3.6 không khả dụng. Một task Antigravity tại một thời điểm, Codex rà soát diff/test và đóng task. Chạy chế độ accept-edits có chặn terminal; Codex tự chạy lệnh cần thiết. Không dùng chế độ bỏ qua toàn bộ quyền đã bị từ chối ở lượt trước.

Baseline: HEAD f31397f; chỉ README.md có thay đổi trước đợt này và cần giữ bản đầy đủ. Đợt trước đã được hoàn tác. Cấu hình riêng trên máy trỏ SQL Server, Demo=false: mọi HTTP test mới bắt buộc override provider/demo/data-directory/AI để không chạm SQL hoặc dịch vụ cá nhân.

| Task | Executor / Model | Write Scope | Depends On | Status |
| --- | --- | --- | --- | --- |
| R0 Cô lập kiểm thử và baseline | Antigravity / Gemini 3.8 Flash (High) | mvc/EnglishFun.Tests/HttpTests.cs và fixture/test mới; docs/artifacts/R0 | Không | reviewed |
| R1 MVC dễ đọc, dọn root, giao diện cổng học tập | Antigravity / Gemini 3.8 Flash (High) | Solution/project, Controllers/Models/Views/wwwroot, docs, công cụ phụ trợ; khóa cụ thể trong prompt | R0 reviewed | reviewed |
| R2 Từ vựng, ngữ pháp, ôn tập cách quãng | Antigravity / Gemini 3.8 Flash (High) | Modules/nội dung mới, Data/migrations/test/admin | R1 reviewed | reviewed |
| R3 Luyện đề, lịch sử, hồ sơ/tài khoản | Antigravity / Gemini 3.8 Flash (High) | Modules Practice/Profile, bảo vệ phiên/reset password và mail adapter, test | R2 reviewed | reviewed |
| R4 Coach có hàng đợi/hạn mức và cấu hình triển khai | Antigravity / Gemini 3.8 Flash (High) | Coach/jobs/worker/history/config/test, hướng dẫn vận hành | R3 reviewed | reviewed |
| R5 Nghiệm thu, tài liệu UML, source ZIP | Codex | Tests, browser QA, README, tài liệu và artifact | R4 reviewed | reviewed |
| LIVE Kết nối và ra mắt công khai | Chưa chạy | Hosting, domain, email, AI API, SQL triển khai | Cấu hình và ngân sách của người dùng | needs input; không chặn phát triển cục bộ |

## Điều kiện nghiệm thu

### Follow-up sau bàn giao — 07/11/2026

| Follow-up | Trạng thái sau kiểm chứng | Bằng chứng |
| --- | --- | --- |
| R3-FIX1 thu hồi link reset cũ | reviewed | Audit 1/1; Release 90/90; migration `R3Fix1InvalidateResetLinks`, SQLite cũ giữ dữ liệu |
| R4-FIX1 tách polling/gửi Coach | reviewed | Audit 1/1; Coach HTTP 19/19, POST 429 + Retry-After, GET chủ sở hữu không bị hạn mức gửi |
| R4-FIX2 speaking-text | reviewed cục bộ | Audit 1/1; 4 regression chính; IAB hai bài Speaking và lịch sử đúng loại |
| R4-FIX3 nonce audio | reviewed trong giả lập | Audit JS, JS chính và HTTP gửi hai lượt/same-nonce đạt; chưa dùng microphone thật |
| R4-FIX4 demo/live | reviewed trong giả lập | Demo có cấu hình vẫn không gọi adapter; live giả lập và thiếu cấu hình đạt |
| R4-FIX5 stream 100 KB | reviewed trong giả lập | 6 regression writing/audio, thiếu/sai Content-Length đạt |
| R4-FIX6 điểm âm học | reviewed trong giả lập | Audit 1/1; text/audio transcript giả lập xóa điểm, giữ điểm ngữ pháp |

Audit độc lập: test cũ 84/84 .NET và 6/6 Python đạt, nhưng 4 regression riêng và 1 mô phỏng callback JS phát hiện lỗi. Kết quả hiện tại: **needs refactor**; giữ nguyên lịch sử R1–R5 đã reviewed, không coi các follow-up là đã sửa.

Owner Codex/Lien, trạng thái assigned: R3-FIX1 (thu hồi link reset khi đổi mật khẩu); R4-FIX1 (polling/rate limit); R4-FIX2 (speaking-text lưu thành writing); R4-FIX3 (nonce audio lượt sau); R4-FIX4 (demo/live không thống nhất); R4-FIX5 (giới hạn body AI); R4-FIX6 (validation điểm âm học, P3).

Read/Write Scope, bằng chứng, tiêu chí nghiệm thu và giới hạn kiểm chứng từng mục: [báo cáo audit](artifacts/AUDIT-2026-11-07/REPORT.md). LIVE chờ R3-FIX1, R4-FIX1–FIX5 và cấu hình triển khai; xử lý R4-FIX6 trước khi đổi adapter. Không thực hiện sửa runtime trong lượt audit này.

- Project Web và Tests hiện trực tiếp dưới solution; MVC chia file theo tính năng, Razor dễ đọc.
- Không rải CMD/PowerShell ở root, chạy chính bằng profile Visual Studio.
- Luồng tự học và quản trị có dữ liệu lưu thật, kiểm tra quyền/ownership/CSRF/idempotency.
- Demo được gắn nhãn, không giả đánh giá AI hoặc chứng chỉ. Nội dung mẫu không gọi là đề thi thật.
- Migrations có trong source; không tự áp dụng vào SQL cá nhân hoặc xóa dữ liệu cũ.
- Test dùng database riêng, kiểm tra âm tính cho auth/rate/score; browser 360px và desktop.
- Không push/deploy/thu phí, không dùng credential ngoài cấu hình được yêu cầu, không tuyên bố tải 1 triệu nếu chưa đo.

## Audit

R0 reviewed: conversation cc9d48b7-275b-48b1-a3ab-fbec834b7d1a, Gemini 3.8 Flash (High), 1 vòng refactor. Codex kiểm tra toàn bộ diff trong scope và tự chạy Release: 18/18 test đạt; không thay code Web, không gọi SQL hoặc AI cá nhân. R1 được mở.


## Tạm dừng theo yêu cầu người dùng — 06/11/2026

Người dùng chọn dừng tại bước giao diện để xử lý quyền trình duyệt. Antigravity và server preview đã dừng; không chạy R2-R5. Giữ mọi thay đổi R1, không hoàn tác.

R1 conversation: 2ab47580-2992-41e4-b30d-688ad57469e9, Gemini 3.8 Flash (High). Lượt chính hết print-timeout 20m; đã build Web/Tests Release thành công, EF xác nhận không đổi model schema. Kết quả trước refactor: 22/23 test đạt, lỗi test so sánh HTML literal. Refactor1 đang thực hiện thì tạm dừng; chưa chạy lại test sau refactor và chưa nghiệm thu giao diện. Khi tiếp tục phải kiểm tra diff hiện tại và trạng thái task, không khởi động task kế tiếp trước review R1.

Browser mở http://127.0.0.1:5080 bị saved permission/managed policy chặn; không dùng địa chỉ khác hay công cụ khác để vượt chặn. Chờ người dùng xử lý và yêu cầu tiếp tục.

06/11/2026: Người dùng yêu cầu tiếp tục; IAB cục bộ qua mcp__cua_repl mở đúng origin thành công. Đã kiểm thử lại sau sửa Coach: 23/23 Release đạt. Chi tiết tại docs/artifacts/R1/verification.md. R1 đang review, chưa đóng; R2-R5 chưa mở.


07/11/2026 Master R1 reviewed: R0 test files/Data/migrations/config preserved after relocation; Controller/Service token diff reviewed, Models separated, Razor forms/auth/CSRF contracts preserved, JS safe text rendering/microphone cleanup and responsive CSS reviewed. Release 20/20 passed after replacing 3 static mirror UI tests with real-route/role checks. Local IAB evidence: 5 exercise types completed, +30 XP/streak; CAT12 completed with trajectory/result; Home desktop/360/menu/Escape, student Dashboard, Admin and table scroll360, Coach speaking-text mock with explicit disclaimer. Real microphone and paid AI not tested; remain integration limits, not R1 runtime claims. R2 opened sequentially.


07/11/2026 Master R2 reviewed: conversation aabf94c9-f93e-4914-a0d6-d6929d1eb926, Gemini3.8 FlashHigh, 2 refactor loops; Codex fixed test naming and bounded Admin pageSize. Release48/48 pass, Web0warnings0errors. Generated migration AddR2VocabularyAndGrammar adds6tables only, idempotent through-r2.sql includes new migration, no pending model changes; no database update/SQL personal access. IAB desktop/360: save word->flip->Good->due0, grammar3/3->explanations/history, admin createword and8topics24questions; document scrollWidth=clientWidth at360. PreviewR2 cloned previewR1; prior lesson1/XP30/CEFR A1 retained. R3 unlocked. Real services not exercised.

### Follow-up R2-FIX1 — queued with R5 integration (07/11/2026)
Post-closeout visual review using a newly registered isolated-preview account found Review/Index says all cards completed when TotalSavedCount=0, plus unqualified scientific wording/internal farm jargon. Scope: Views/Review/Index.cshtml only; distinguish no saved words from no due cards, link Vocabulary; use neutral schedule explanation. Acceptance: browser checks both0saved and saved-but0due, desktop360. No backend/schema/XP change; original R2 reviewed history preserved. Does not invalidate R3 dependencies.


07/11/2026 Master R3 reviewed: Gemini 3.8 Flash (High), conversation bcfe6364-0c4f-4b23-8d83-6f426b35b390, 2 refactor loops. Codex fixed EF child insert and saved-version token, UTC test clock, admin MCQ validation, and an incorrect failure-test claim. Release 67/67 pass, Web 0 warnings/0 errors. Migration AddR3PracticeAndAccounts adds 6 tables only; through-r3.sql includes R3; EF reports no pending model. No database update against SQL Server. Local IAB on isolated preview-r3: retained 1 lesson/30 XP/A1 from R2, saved two answers across reload, submitted A1 2/12 with explanations/history, student denied AdminPractice, admin saw three 12-question sets, history/admin 360px no document overflow. Password change/reset covered by isolated HTTP tests; no real SMTP or external service exercised. R4 unlocked. R2-FIX1 remains queued for R5 integration.


