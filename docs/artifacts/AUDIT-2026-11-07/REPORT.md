# Rà soát sau bàn giao — 07/11/2026

**Cập nhật 08/11/2026:** R4-FIX2–FIX6 đã được sửa và kiểm chứng cục bộ; báo cáo phát hiện ban đầu và lịch sử closeout bên dưới được giữ nguyên. Bằng chứng theo từng ID, test 110/110 .NET, 4/4 audit, 6/6 Python, JS, giao diện và bản ZIP giải nén thử tại [RECHECK.md](RECHECK.md) cùng [`evidence/`](evidence/). Đây chưa phải chứng nhận AI/SMTP/SQL Server thật hoặc ra mắt công khai.

**Kiểm tra độc lập mới nhất:** xác nhận R3-FIX1 và phần mã R4-FIX1; R4-FIX2–FIX6 còn tồn tại/chưa sửa. Test chính 92/92 .NET, 6/6 Python; audit 2 đạt/2 lỗi, callback nonce vẫn lỗi. Chi tiết tại [RECHECK.md](RECHECK.md). Các bằng chứng 84/84 bên dưới là lịch sử audit ban đầu.

## Tiến độ sửa sau audit

- **R3-FIX1 reviewed:** token reset gắn SecurityStamp lúc phát hành; đổi/reset mật khẩu xoay stamp và thu hồi mọi link chưa dùng trong giao dịch. Link cũ vô hiệu ở GET/POST, kể cả token ghi muộn từ yêu cầu đồng thời. Bộ test chính 90/90 tại mốc R3, audit regression R3-FIX1 1/1; kiểm thử nâng SQLite cũ giữ dữ liệu đạt. EF migration `R3Fix1InvalidateResetLinks` và `through-r3-fix1.sql` sinh ngoại tuyến, không chạy SQL Server cá nhân. Hai assertion mới về tiêu đề trang được chỉnh vì Razor cố ý giữ tiêu đề cả khi link sai; kiểm tra thay bằng việc form mật khẩu bị ẩn, đồng thời giữ các assertion lỗi/mật khẩu không đổi. **R4-FIX1 kiểm chứng mã:** hạn mức 8/phút chỉ áp cho POST Coach/Audio; GET Status/Job/History giữ kiểm tra chủ sở hữu, không tiêu hạn mức gửi. Polling một yêu cầu mỗi lượt, backoff khi 429/5xx/lỗi mạng và hiển thị trạng thái; 429 có Retry-After. Audit regression 1/1, Coach HTTP 19/19; toàn bộ .NET Release 92/92 và Python 6/6. Chưa có bằng chứng UI mới.
- **R4-FIX2 bị chặn:** audit `SpeakingTextMustRemainSpeakingInQueue` vẫn thất bại: expected `speaking`, actual `writing`. Antigravity headless trả nguyên văn `jetski: no output produced — a tool required the "read_file" permission that headless mode cannot prompt for, so it was auto-denied.`; log chi tiết `permission check failed for read_file .../EnglishFun.Web/Controllers/CoachController.cs: user denied permission for read_file(...)` và `Do not attempt to circumvent this denial...`. Không thử truy cập lại bằng công cụ khác. R4-FIX3–FIX6 chưa bắt đầu; chưa có ZIP mới. Lệnh khởi chạy bản thử cục bộ bị `exec_command` chặn với `Rejected: blocked by policy`. Trình duyệt tích hợp cục bộ `mcp__cua_repl` mở đúng `http://127.0.0.1:5080` nhưng trả nguyên văn `Browser Use cannot open http://127.0.0.1:5080 in tab 4. Browser reported: net::ERR_CONNECTION_REFUSED`; chưa có bằng chứng UI mới.

---

Kết luận: **needs refactor**, chưa đủ điều kiện ra mắt công khai. Bộ test cũ đạt nhưng chưa bao phủ các tình huống bên dưới. Đây là các phát hiện sau closeout; giữ lịch sử R1–R5 reviewed, mở follow-up mới thay vì sửa lại lịch sử.

## Phạm vi và kiểm chứng

- Đối chiếu PRODUCT-PLAN, ACCEPTANCE, báo cáo R5, mã tài khoản/Coach/queue/worker, các đường đi chính của Practice/Grammar/Review và fixture kiểm thử. Đây không phải chứng nhận toàn bộ hệ thống hoặc kiểm thử xâm nhập đầy đủ.
- `dotnet test EnglishFun.sln -c Release --no-restore -m:1 -nr:false`: **84/84 đạt**, 0 bỏ qua; Web và Tests biên dịch thành công.
- `py -3.12 -m pytest services/EnglishFun.Ai/test_ai.py -q`: **6/6 đạt**, 1 cảnh báo Starlette/httpx deprecation.
- `dotnet test docs/artifacts/AUDIT-2026-11-07/EnglishFun.Audit.csproj -c Release -m:1 -nr:false`: **4/4 thất bại ở assertion hành vi mong muốn**, xác nhận 4 khoảng trống. Project này tách khỏi solution; không làm thay đổi 84 test hiện có.
- `node docs/artifacts/AUDIT-2026-11-07/audio-nonce-repro.cjs`: assertion thất bại, xác nhận JS bỏ mã mới do máy chủ cấp. Chạy callback JS thật với mạng/audio giả lập, không phải thử microphone thật.
- HTTP test dùng WebApplicationFactory và TestEnvironmentScope, SQLite/thư mục riêng, AI URL/key rỗng. Không gửi email, không gọi AI trả phí, không chạm SQL cá nhân.
- Chưa kiểm tra lại UI trong trình duyệt ở lượt audit này; bằng chứng browser R1–R5 là báo cáo cũ, không tính thành bằng chứng mới. Chưa đo tải, chưa xác nhận SQL Server/SMTP/AI thực tế.
- Baseline Git HEAD `56e4e2c`; nhiều thay đổi R1–R5 còn chưa commit, gồm việc chuyển `mvc/` và `ai-service/` sang cấu trúc mới. Không coi các file chuyển chỗ là file thừa để xóa.

## Các lỗi / khoảng trống đã ghi nhận

### R3-FIX1 — P1: link reset cũ vẫn hoạt động sau khi đổi mật khẩu

- Vị trí: `EnglishFun.Web/Controllers/ProfileController.cs:158–175`, `EnglishFun.Web/Controllers/AccountController.cs:261–291`, `EnglishFun.Web/Models/Entities/PasswordResetToken.cs`.
- Đổi mật khẩu xoay SecurityStamp của phiên đăng nhập nhưng không thu hồi token reset đã phát hành. Reset kiểm tra hash/UsedAt/ExpiresAt, không gắn token với phiên bản bảo mật khi phát hành.
- Tái hiện: tạo link hợp lệ → đổi mật khẩu bằng mật khẩu hiện tại trong Profile → sử dụng link cũ còn hạn để đặt mật khẩu khác. Kiểm thử xác nhận đổi mật khẩu ban đầu thành công nhưng sau reset mật khẩu đó không còn dùng được.
- Ảnh hưởng: người đang giữ link cũ còn có thể thay mật khẩu trong thời hạn link, dù chủ tài khoản vừa đổi mật khẩu.
- Nghiệm thu: đổi hoặc reset mật khẩu phải vô hiệu mọi link reset cũ của tài khoản theo giao dịch/concurrency an toàn; kiểm tra cả nhiều link và gửi đồng thời.

### R4-FIX1 — P2: tự cập nhật trạng thái bị giới hạn như gửi bài

- Vị trí: `Controllers/CoachController.cs:11`, `Program.cs` policy coach 8 lần/phút; `Views/Coach/Job.cshtml` poll 2,5 giây; `wwwroot/js/site.js:383–465` poll 2 giây.
- `[EnableRateLimiting("coach")]` đặt trên cả controller, bao gồm GET Status/History/Job. Test gọi Status của job thuộc chính chủ: lần 1–8 là 200, lần 9 là **429** trong cùng cửa sổ. UI tự poll nhanh hơn mức cho phép; mở trang/gửi bài còn dùng thêm lượt.
- Ảnh hưởng: job chậm có thể không cập nhật được kết quả trong lúc bị giới hạn; History/Job cũng có thể bị chặn. Không khẳng định mọi job đều lỗi vì job nhanh vẫn hoàn tất trước ngưỡng.
- Nghiệm thu: tách hạn mức gửi bài và đọc trạng thái; poll/backoff/Retry-After phù hợp. Kiểm tra job xử lý trên 30–60 giây và nhiều tab.

### R4-FIX2 — P2: Speaking bằng văn bản được lưu và chấm như Writing

- Vị trí: `Controllers/CoachController.cs:90`, `Services/CoachQueueService.cs:139`, `Services/CoachWorker.cs:231–270`.
- Controller nhận Kind=speaking nhưng luôn gọi SubmitWritingJobAsync; queue hardcode kind=writing. HTTP regression: mong speaking, thực tế **writing**.
- Ảnh hưởng: worker gọi endpoint writing, lịch sử phân loại sai, không có transcript theo luồng speaking-text.
- Nghiệm thu: giữ đúng loại kỹ năng xuyên suốt form → queue → worker → adapter → lịch sử; kiểm tra cả demo và live giả lập.

### R4-FIX3 — P2: gửi bản ghi âm tiếp theo dùng nonce không hợp lệ

- Vị trí: `wwwroot/js/site.js:374–453`, `Controllers/CoachController.cs` Audio trả `nonce` đã được bảo vệ.
- JS không dùng initialData.nonce. Sau Succeeded, nó ghi chuỗi tự tạo `nonce-...` vào input; ValidateAndExtractNonce chỉ chấp nhận token do server bảo vệ.
- Kiểm thử callback JS xác nhận input chứa nonce tự tạo thay vì token mới trong phản hồi. Lần gửi tiếp theo sau thành công sẽ bị từ chối; sau thất bại có thể dùng lại nonce cũ và trả về job cũ thay vì tạo lượt mới.
- Nghiệm thu: dùng token server cấp cho lượt tiếp theo; xác định rõ retry cùng job và tạo job mới. Test hai lần gửi liên tiếp, thành công/thất bại và reset bản ghi âm.

### R4-FIX4 — P2: cấu hình demo và AI thật không thống nhất giữa service/worker

- Vị trí: `Services/CoachService.cs:135–161`, `Services/CoachWorker.cs:282–283`.
- Khi Development + Database:Demo=true nhưng đã cấu hình đủ Ai:BaseUrl/ServiceKey, service gọi AI và chấp nhận mode=live; worker lại yêu cầu mode=mock chỉ dựa trên cờ Demo. Phản hồi live hợp lệ sẽ bị loại ở bước cuối.
- Bằng chứng: đối chiếu nhánh mã; **chưa chạy nhà cung cấp thật hoặc kiểm thử tích hợp riêng cho tổ hợp cấu hình này**.
- Nghiệm thu: quy định chế độ AI độc lập/rõ ràng; service và worker dùng cùng quyết định, kiểm tra ma trận demo/live/cấu hình thiếu. Không tự chuyển sang live hoặc tiêu ngân sách khi người dùng chưa cấu hình/chấp thuận.

### R4-FIX5 — P2: giới hạn phản hồi AI 100 KB kiểm tra sau khi đọc hết

- Vị trí: `Services/CoachService.cs:146–153`, `226–232`.
- SendAsync mặc định buffer toàn bộ nội dung, sau đó ReadAsByteArrayAsync đọc hết trước khi so kích thước. Vì thế giới hạn 100 KB không giới hạn lượng dữ liệu được tải/buffer trong bộ nhớ như chú thích hiện tại.
- Ảnh hưởng: adapter/provider lỗi có thể trả dữ liệu lớn và làm tăng bộ nhớ không cần thiết. **Không thực hiện thử làm cạn bộ nhớ hay khẳng định đã xảy ra OOM**.
- Nghiệm thu: nhận headers trước và đọc stream có giới hạn thực tế, dừng khi quá ngưỡng; test cả thiếu/sai Content-Length và body lớn, cho cả writing/audio.

### R4-FIX6 — P3: bộ kiểm tra C# vẫn nhận điểm phát âm từ kết quả văn bản

- Vị trí: `Services/CoachService.cs:243–370`; tham số isSpeaking chưa được sử dụng.
- Unit regression đưa live B1 với pronunciation=9 và fluency=9: validator chấp nhận và giữ nguyên cả hai. Không ràng buộc nguồn bằng chứng âm thanh.
- Giới hạn phát hiện: Python adapter hiện đã đặt hai điểm này thành null nên **chưa chứng minh luồng mặc định đang hiển thị điểm giả**. Đây là khoảng trống lớp kiểm tra C# nếu thay adapter hoặc nhận phản hồi sai.
- Nghiệm thu: từ chối hoặc xóa các điểm âm học không có cơ sở; kiểm tra endpoint văn bản và audio-chỉ-transcript. Không dùng văn bản để suy diễn phát âm.

## Follow-up và giới hạn closeout

Owner: Codex/Lien. Tất cả follow-up trên ở trạng thái **assigned / chưa sửa**. Read/Write Scope là các file nêu trong mỗi mục, fixture/test liên quan; R3-FIX1 có thể cần entity/migration nếu chọn gắn phiên bản bảo mật. Không áp migration lên dữ liệu cá nhân. Kiểm chứng mỗi fix bằng regression tương ứng, test chính, sau đó kiểm tra UI khi có quyền.

LIVE bị chặn bởi R3-FIX1, R4-FIX1–FIX5 và các cấu hình triển khai đã ghi trước đó; R4-FIX6 cần xử lý trước khi dùng adapter khác. Không sửa trạng thái reviewed trong lịch sử, không coi bản ZIP đã bàn giao là đã chứa các bản sửa chưa thực hiện.

Lượt audit này chỉ thêm báo cáo và công cụ tái hiện; không đổi runtime, không sửa schema, không push, không deploy, không chạy Antigravity mới. Bản thân lỗi được kiểm chứng trực tiếp thay vì dựa vào báo cáo hoàn thành của agent.

