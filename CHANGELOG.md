# Changelog

## 2026-11-08 — Follow-up R4-FIX2–FIX6

- Speaking dạng văn bản giữ đúng `Kind=speaking` từ form đến queue, worker, endpoint adapter và lịch sử. Ghi âm dùng nonce do máy chủ cấp cho lượt kế tiếp; token cũ chỉ dùng gửi lại cùng job khi chưa có biên nhận.
- Cờ Demo ngăn mọi gọi adapter AI dù đã cấu hình URL/khóa; worker dùng cùng quyết định. Writing/audio giới hạn body phản hồi 100 KB trong lúc đọc stream. Điểm pronunciation/fluency bị xóa khi chỉ có văn bản hoặc transcript.
- Build Release 0 warning/0 error; 110/110 .NET, 4/4 audit, 6/6 Python, JS nonce/polling đạt. IAB với SQLite riêng kiểm tra desktop/360px, hai bài Speaking và lịch sử. Chưa thử microphone, AI/SMTP/SQL thật hoặc triển khai công khai. Chi tiết tại `docs/artifacts/AUDIT-2026-11-07/RECHECK.md`.
- ZIP nguồn mới `EnglishFun-MVC-AUDIT-FIXES-2026-11-08-source.zip` đã được giải nén thử vào thư mục độc lập; restore/build và toàn bộ .NET, audit, Python, JS đạt. ZIP R5 cũ được giữ nguyên và không được ghi là chứa các follow-up này.

## 2026-11-07 — Follow-up R4-FIX1 sau audit

- Giới hạn 8 yêu cầu/phút cho hai POST gửi Coach; GET trạng thái, công việc, lịch sử không tiêu hạn mức nhưng vẫn kiểm tra chủ sở hữu. Trả Retry-After khi 429; polling giao diện không chồng yêu cầu và có backoff/thông báo lỗi. Audit regression 1/1 và Coach HTTP 19/19 đạt. Chưa kiểm tra lại UI trình duyệt ở mốc này.
- Toàn bộ .NET Release 92/92 và Python 6/6 đạt sau R4-FIX1. R4-FIX2 vẫn tái hiện (speaking-text thành writing); Antigravity headless từ chối quyền `read_file` khi tiếp tục, nên dừng theo quyền hiện có. R4-FIX3–FIX6 và ZIP nguồn mới chưa thực hiện. Lệnh khởi chạy bản thử trên cổng 5080 bị `exec_command` từ chối (`Rejected: blocked by policy`); trình duyệt cục bộ `mcp__cua_repl` xác nhận `net::ERR_CONNECTION_REFUSED`, chưa có bằng chứng UI mới.

## 2026-11-07 — Follow-up R3-FIX1 sau audit

- Link reset mật khẩu gắn với SecurityStamp tại lúc phát hành. Đổi hoặc reset mật khẩu xoay stamp và thu hồi mọi link cũ trong giao dịch; link ghi muộn với stamp cũ cũng bị từ chối. Thêm kiểm thử nhiều link, GET/POST, cạnh tranh và giữ phiên; Release 90/90, audit regression 1/1.
- SQLite Development cũ được bổ sung cột mới theo cách cộng thêm và kiểm tra giữ dữ liệu. Sinh migration `R3Fix1InvalidateResetLinks` cùng script idempotent `through-r3-fix1.sql`; chưa áp dụng lên SQL Server cá nhân. R1–R5 giữ trạng thái reviewed trong lịch sử.

## 2026-11-07 — Audit sau bàn giao, follow-up chưa sửa

- Test hiện có: 84/84 .NET, 6/6 Python đạt. Audit riêng tái hiện link reset cũ vẫn đổi được mật khẩu sau đổi mật khẩu; poll Status bị 429 ở lần 9; speaking-text lưu thành writing; validator C# giữ điểm âm học không có cơ sở. Callback JS tái hiện nonce audio lượt tiếp theo bị thay bằng chuỗi tự tạo.
- Mở R3-FIX1 và R4-FIX1–FIX6, Owner Codex/Lien, assigned; có thêm phát hiện bằng đọc mã về cấu hình demo/live và giới hạn buffer phản hồi AI. Chi tiết/phân biệt mức bằng chứng ở docs/artifacts/AUDIT-2026-11-07/REPORT.md.
- Giữ lịch sử R1–R5 reviewed; LIVE cần các follow-up và cấu hình triển khai. Chưa sửa runtime, chưa cập nhật ZIP, không truy cập SQL cá nhân hoặc dịch vụ trả phí.

## 2026-11-07 — R4/R5: Coach và bàn giao cục bộ

- R4 bổ sung hàng đợi Coach bền vững, hạn mức ngày, trạng thái/lịch sử theo tài khoản, xử lý lại và dọn audio/nội dung; demo gợi ý quy tắc không cấp điểm hoặc CEFR. Sinh migration `AddR4CoachQueueAndQuotas` và script idempotent `through-r4.sql`, không áp dụng lên SQL Server cá nhân. Release 84/84, Python 6/6; browser cục bộ kiểm tra Pending → Succeeded, snapshot, lịch sử và 360px.
- R5 sửa thông báo sổ từ trống ở Review và Dashboard, đối chiếu tài liệu với mã MVC hiện hành, thêm sơ đồ/thuyết minh thực thể và luồng, làm sạch cấu hình mẫu và công cụ SQL chỉ kiểm tra kết nối. Build Release 0 cảnh báo/0 lỗi, 84/84 test .NET, 6/6 test Python. Kiểm tra browser hai trạng thái ôn tập và 360px. Gói ZIP nguồn sạch nằm ngoài project.
- Bản này chạy cục bộ. SQL Server cá nhân, SMTP/AI thật, microphone thật, tải lớn và triển khai công khai chưa được kiểm chứng.

## 2026-11-06 — Chuyển sang ASP.NET Core MVC

- Viết lại ứng dụng bằng C#, Razor Views và Entity Framework Core trên .NET 10; thêm EnglishFun.sln để mở trong Visual Studio.
- Tách Controllers, Models, Views, Services và Data; giữ AI Python là tích hợp tùy chọn.
- Demo độc lập bằng SQLite, hai tài khoản mẫu không có mật khẩu mặc định; SQL Server dùng database mới DACN_CNTT_KTB_MVC.
- Bổ sung cookie auth, chống giả mạo POST, phân quyền tại server, mã lần gửi và giao dịch chống lặp phần thưởng.
- Hoàn thiện lộ trình, 12 câu CAT, 5 dạng bài học, XP/tim/chuỗi học/xếp hạng, Coach và quản trị nội dung.
- Dọn source Node/Next.js/Prisma khỏi bản MVC; giữ ZIP dự phòng riêng và lịch sử Git. Không sửa database Node cũ.
- Build thành công không cảnh báo; 16 kiểm thử tự động đạt.
- Kiểm tra bằng trình duyệt: 5 dạng bài học, kết quả +30 XP, mở khóa bài kế tiếp, Writing có nhãn minh họa, lộ trình ở 360 px không tràn ngang.
- Chưa xác nhận kết nối SQL Server dưới tài khoản Windows của người dùng, dịch vụ AI live hoặc microphone thật; đã cung cấp migration, script SQL và launcher kết nối.


## Lịch sử bản Node trước chuyển đổi

# Tiến độ triển khai

## Bản lưu chạy local trong Visual Studio

- Thêm package.json gốc, npm run setup/demo và CHAY-DEMO.cmd. Demo thuần ép dùng mock adapter, tự khởi tạo tài khoản minh họa và chặn toàn bộ live API/refresh; không cần Antigravity, SQL Server hoặc khóa AI.
- Dọn 28 tệp điều phối/ảnh/báo cáo agent cũ cùng bộ dựng .next-check. Lưu bản sao lịch sử trong vùng làm việc trước khi xóa; Git vẫn giữ các commit cũ. Chuyển hợp đồng API sang docs/ và hướng dẫn Docker sang HUONG-DAN-DOCKER.md.
- Giữ mã nguồn, tests, các lockfile, tùy chọn SQL Server/PostgreSQL/AI, .git và cấu hình local. ZIP xuất từ mã nguồn đã commit không chứa .env, Git, thư viện cài sẵn hoặc cache build.
- Xác minh demo: 12 kiểm thử frontend qua và production build qua. Khi build lặp vào cache Windows cũ bị EPERM, đã build thành công ở thư mục kiểm chứng mới; không chỉnh quyền hệ thống.


## SQL-01-FIX2 — PowerShell command quoting

- Log người dùng trước đợt MVC xác nhận một endpoint TCP cục bộ đã kết nối đúng instance, db push đồng bộ schema và seed thành công. Lỗi bước 5 là Node eval mất dấu nháy khi gọi từ Windows PowerShell, không phải lỗi kết nối DB.
- Chuyển truy vấn kiểm tra sang backend-core/scripts/verify-database.js và gọi bằng đường dẫn tệp, bỏ node -e. Không thay đổi cổng, database hoặc dữ liệu mẫu.

## SQL-01-FIX1 — named-instance TCP discovery

- Người dùng đã tạo được DACN_CNTT_KTB bằng Windows Authentication. Prisma db push lỗi P1001 ở tên instance kèm cổng 1433; chưa phải lỗi schema/dữ liệu.
- Launcher mới dò các TSQL IPv4 listener ONLINE qua DMV, xác minh bằng sqlcmd TCP, rồi ghi lại DATABASE_URL tới địa chỉ/cổng đã xác minh. Giữ nguyên JWT/service keys và không xóa DB.
- Nếu không có TCP listener, hướng dẫn bật TCP/IP và restart đúng instance; không tự thay đổi dịch vụ, firewall, Mixed Mode hoặc quyền SQL. Cú pháp launcher được kiểm tra, kết nối thật cần người dùng chạy lại.

## SQL-01 — SQL Server local theo yêu cầu người dùng

- Thêm client SQL Server Prisma 6 riêng để dùng Windows Authentication, giữ nguyên client PostgreSQL Prisma 7. Thêm schema NVARCHAR(MAX)/NoAction, JSON codec và kiểm thử transaction/read-write codec.
- Thay JSON-specific filter trong kiểm tra lịch sử câu hỏi bằng kiểm tra tương thích hai database. Không đổi API frontend.
- Có launcher KET-NOI-SQLSERVER.cmd/.ps1 và SQLSERVER.md cho instance người dùng cung cấp. Không xóa DB hoặc thay đổi dịch vụ SQL/Windows. Không xin/gửi mật khẩu.
- Validate/generate/load SQL client và 12 kiểm thử backend qua; audit connector sạch sau cập nhật dependency config. Truy vấn SQL thật từ phiên công cụ vẫn timeout khi tìm instance, nên chưa đóng SQL-01.

## UI-01-FIX1 — Codex fixes authorized by user

- Sửa hai lỗi đã tái hiện: phản hồi đăng nhập/refresh cũ không thể ghi lại token sau logout/đổi danh tính; mock review yêu cầu trả lời đúng tất cả câu hỏi mới trước khi hồi tim.
- Bổ sung idempotency cho lượt trả lời, kiểm tra câu hỏi thuộc bài, kiểm tra matching và điều kiện hoàn thành. Chỉnh kiểm thử cũ để thực sự làm bài/ôn tập thay vì chỉ gọi nhận thưởng.
- Kết quả: 11/11 kiểm thử client qua, TypeScript qua, production build qua. 4 trang trả HTTP 200 trong máy chủ kiểm chứng tạm. Không push/deploy; toàn dự án vẫn chờ DB/AI live integration QA.

## UI-01 review loop 2 outcome

- Codex xác minh TypeScript, 5 kiểm thử chức năng và ảnh demo mobile đã cải thiện.
- Hai kiểm thử lỗi độc lập vẫn fail: pending token refresh ghi lại token sau logout; mock review thưởng tim khi chưa trả lời câu hỏi ôn mới. Không chấp nhận báo cáo hoàn tất.
- Đã dùng đủ 2 lượt sửa cho các vấn đề này; dừng vòng lặp Antigravity và yêu cầu người dùng quyết định hướng xử lý. Không đổi model hoặc chạy vòng thứ ba. Chưa đóng UI-01/QA và chưa push.

## UI-01 review loop 1 outcome

- Scope hợp lệ; TypeScript độc lập qua. Mobile screenshot không tràn ngang nhưng chỉ chụp anonymous/live error, chưa có bằng chứng demo dashboard chứa stats/path.
- AI/admin wrappers và loại order/fill đã cải thiện. Chưa pass: dashboard dùng ID khóa mock; hydrateMe chưa được gọi; review vẫn gọi review_quick; matching admin gửi answer string; mock completeLesson/review còn thưởng không idempotent. Chuẩn bị loop 2 tại UI-01-REVIEW-2.md.
- Chưa đóng UI-01 hoặc mở QA/Git push. Không thay model.

## UI-01 first handoff review

- Antigravity bàn giao client và 10 ảnh chụp. Codex chạy độc lập `npx tsc --noEmit --incremental false`: qua.
- Kết luận: needs refactor. Ảnh 360px bị cắt ngang; attemptId không đúng UUID; order/fill/matching shape không khớp; admin response wrappers/stat fields sai; AI scale/nullability/feedback sai; demo tự bật; còn dùng Next 15.1.7 cũ. Xem UI-01-REVIEW.md để sửa đủ phạm vi.
- Chuẩn bị SUA-GIAO-DIEN.cmd để người dùng tiếp tục đúng conversation bằng Windows login. Đây là review loop 1; không tạo task mới và không closeout.

## UI-01 retry

- Người dùng đã chạy launcher. Headless print bị Antigravity từ chối command permission nhưng vẫn trả exit code 0; client/ vẫn trống. Không coi là hoàn tất.
- Đổi launcher sang --continue --prompt-interactive, giữ model gemini-3.8-flash-high và accept-edits. Quyền lệnh được hỏi trực tiếp, không tự động bỏ qua toàn bộ quyền.

## 2026-11-06

- Người dùng cho phép Gemini 3.8 Flash (High) thay cho 3.6 không khả dụng. Không sửa skill toàn cục.
- Chuẩn bị hợp đồng API, UI skill, task UI-01 và Git baseline nhánh TrungKien.
- Viết backend Express/Prisma/PostgreSQL, cache Redis và AI FastAPI. Có 8 kiểm thử backend và 4 kiểm thử AI qua; Prisma validate/generate qua.
- Review ban đầu: đã bổ sung giới hạn byte mật khẩu bcrypt, chống replay placement, idempotency answer/completion, refresh rotation, CSRF origin và ôn tập hồi tim có cooldown.
- Chưa closeout CORE-01/AI-01: chưa có DB/Redis integration, concurrent transaction tests hoặc AI live evidence. UI-01 chưa chạy; không có conversation ID để báo cáo.
- Quyền D: chưa được cấp; chuẩn bị trong outputs. Không push/deploy. Launcher dành cho người dùng chạy Antigravity bằng đăng nhập Windows; giữ kiểm soát quyền thay vì tự động bỏ qua mọi yêu cầu.

## 2026-11-06 — R0: Cô lập HTTP tests
Đã sửa fixture để ghi đè cấu hình SQL/AI cá nhân bằng SQLite và Development riêng, khôi phục env sau test, chặn HTTP ngoài và kiểm tra đường dẫn dữ liệu. Codex review: 18/18 test Release đạt, 1 vòng refactor Antigravity. Không thay đổi database người dùng.

## 07/11/2026 — R3 reviewed

- Luyện đề A1/B1/B2, lưu đáp án và chấm theo snapshot; lịch sử hợp nhất; hồ sơ và khôi phục mật khẩu với security stamp và email preview Development.
- Release 67/67; trình duyệt SQLite riêng kiểm tra lưu/nộp đề, kết quả, lịch sử, quản trị và 360px. Migration R3/script được sinh, không áp dụng SQL Server cá nhân.
- R3 đóng sau 2 vòng sửa. R4 mở. R2-FIX1 về thông báo sổ từ vựng rỗng còn trong hàng đợi R5.


