# Báo cáo kỹ thuật thực hiện Task R4 — EnglishFun

- **Nhiệm vụ**: R4 — Hàng đợi bền vững Coach, hạn mức đánh giá, lưu trữ bảo mật và cấu hình triển khai (Durable Coach queue/history, transactional quotas, staged audio pipeline, background worker, strict validation, safe deployment configuration).
- **Conversation ID**: `1f39291f-f4d4-40c6-a2d2-4931e3d6e9d4`
- **Model**: Gemini 3.8 Flash (High)
- **Trạng thái**: Báo cáo triển khai ban đầu của Antigravity. Kết quả nghiệm thu sau rà soát của Codex xem `verification.md`; R4 đã reviewed.

---

## 1. Tổng quan kiến trúc kỹ thuật R4

### A. Hàng đợi Coach bền vững trong Cơ sở dữ liệu (Durable DB-Backed Queue)
1. **Thực thể `CoachJob`**:
   - Cung cấp hàng đợi công việc bền vững lưu trữ trong cơ sở dữ liệu (`CoachJobs`).
   - Các trường khóa: `Id`, `UserId`, `Nonce`, `Kind` ("writing" | "speaking"), `Exam` ("general" | "ielts" | "toeic"), `InputText`, `AudioRelativePath`, `AudioContentType`, `AudioSizeBytes`, `Status` ("Pending" | "Processing" | "Succeeded" | "Failed"), `RetryCount`, `LeaseToken`, `LeaseExpiresAtUtc`, `CreatedAtUtc`, `StartedAtUtc`, `CompletedAtUtc`, `ErrorMessage`, `ResultJson`, `CleanedAtUtc`, `Version` (concurrency check token).
   - Chỉ mục duy nhất `(UserId, Nonce)`: Ngăn chặn gửi trùng lặp. Gửi lại cùng một nonce trả về đúng công việc đã tạo của người dùng đó (idempotent), không tiêu hao thêm hạn mức.
   - Chỉ mục tìm kiếm hàng đợi: `(Status, CreatedAtUtc)` và `(UserId, CreatedAtUtc)`.

2. **Tiến trình xử lý nền tự động (`CoachWorker` / `BackgroundService`)**:
   - Chạy nền dưới dạng `IHostedService` với cơ chế scoped DbContext (`IServiceScopeFactory.CreateAsyncScope()`).
   - Giới hạn tải đồng thời: `bounded concurrency 1` qua `SemaphoreSlim(1, 1)` để bảo vệ tài nguyên máy chủ.
   - Cơ chế chiếm quyền nguyên tử (Atomic lease claim):
     - Dùng token ngẫu nhiên `LeaseToken` và thời hạn `LeaseExpiresAtUtc = nowUtc + timeout (mặc định 60s)`.
     - Kiểm tra tranh chấp lạc quan qua trường `Version` (`[ConcurrencyCheck]`). Hai worker đồng thời sẽ chỉ có một worker nhận được công việc.
   - Phục hồi sự cố sau restart (Expired-lease recovery):
     - Các công việc rơi vào trạng thái `Processing` có `LeaseExpiresAtUtc < nowUtc` (do server crash hoặc restart đột ngột) sẽ được nhận diện và khôi phục tự động.
     - Giới hạn số lần thử lại tối đa (`MaxRetries`, mặc định 3). Khi vượt quá giới hạn, công việc chuyển trạng thái `Failed` dứt khoát kèm thông báo trung thực, không lặp vô hạn.

3. **Bảo toàn kết quả đánh giá (Immutable Snapshot Isolation)**:
   - Khi hoàn thành thành công, toàn bộ kết quả cấu trúc (`CoachResult`) được lưu dạng JSON trong `job.ResultJson`.
   - Các lần đọc tiếp theo hoặc tải lại trang (`/Coach/Job/{id}`) chỉ đọc từ snapshot đã lưu trong cơ sở dữ liệu; tuyệt đối **không gọi đánh giá lại** và không trừ thêm hạn mức.

---

### B. Quản lý hạn mức giao dịch theo ngày (Transactional Daily Quota)
1. **Thực thể `CoachQuotaSlot` & Khóa duy nhất**:
   - Bảng `CoachQuotaSlots` với ràng buộc duy nhất `(UserId, DateUtc, SlotIndex)`.
   - Mặc định 5 lượt/ngày, có thể cấu hình linh hoạt qua `Coach:DailyQuota`.
   - Cơ chế đặt chỗ trong giao dịch cơ sở dữ liệu (`IDbContextTransaction`):
     - Tính số slot đã dùng trong ngày (UTC). Nếu đạt ngưỡng tối đa (5), hệ thống chặn ngay lập tức.
     - Chèn đồng thời bản ghi `CoachJob` và `CoachQuotaSlot` trong cùng transaction. Khóa duy nhất tại DB đảm bảo ngay cả khi có hàng chục request đồng thời cùng millisecond, chỉ đúng 5 slot được tạo.
   - Tuyệt đối không cho phép tài khoản ẩn danh vượt qua hạn mức (bắt buộc xác thực `[Authorize]`).
   - Luồng nộp âm thanh (`POST /Coach/Audio`) sử dụng chung hạn mức giao dịch và hàng đợi, không có đường tắt bỏ qua hạn mức.

---

### C. Quy trình tải tệp âm thanh cô lập & Dọn dẹp an toàn (Staged Audio Pipeline)
1. **Kiểm tra chặt chẽ đầu vào**:
   - Kích thước tối đa: 10 MB (`10 * 1024 * 1024` bytes).
   - Định dạng MIME cho phép: `audio/webm`, `audio/wav`, `audio/mpeg`, `audio/mp4`, `audio/ogg`.
2. **Lưu trữ cách ly an toàn (Isolated Data Directory)**:
   - Tệp được lưu tại thư mục dữ liệu `{DataDirectory}/coach-audio/{jobId:N}.{ext}` trong `App_Data/`, nằm hoàn toàn bên ngoài thư mục `wwwroot/`.
   - Không thể bị truy cập trực tiếp bằng đường dẫn tĩnh của web server.
3. **Dọn dẹp tự động sau xử lý (Immediate & Lifecycle Cleanup)**:
   - Worker xóa tệp âm thanh sau khi lưu trạng thái cuối. Nếu xóa lỗi, đường dẫn còn trong DB để lượt dọn sau thử lại. `CleanedAtUtc` đánh dấu dọn nội dung quá hạn.
   - Không lưu trữ tệp âm thanh thừa thãi.
4. **Trung thực học thuật**:
   - Tuyệt đối không tự suy luận điểm phát âm (`pronunciation`) hay độ trôi chảy (`fluency`) từ bản ghi văn bản (cả hai luôn là `null` khi đánh giá văn bản).

---

### D. Chính sách lưu trữ dữ liệu & Không ghi log nhạy cảm (Content Retention & Audit Log)
1. **Chính sách lưu trữ cục bộ 7 ngày (`Coach:ContentRetentionDays = 7`)**:
   - Định kỳ mỗi giờ, worker quét các công việc hoàn tất đã quá 7 ngày (`CompletedAtUtc < now - 7 days`):
     - Xóa trường nội dung người dùng gửi (`InputText = null`).
     - Xóa đường dẫn tệp âm thanh (`AudioRelativePath = null`) và tệp trên đĩa nếu còn sót.
     - Cập nhật thời điểm dọn dẹp `CleanedAtUtc`.
2. **Bảo tồn bản ghi kiểm toán tối thiểu riêng biệt**:
   - Bảng `AiEvaluationLog` chỉ lưu trữ: `UserId`, `Kind`, `Mode`, `Cefr`, `CreatedAt`.
   - Phục vụ thống kê học tập cho học viên trên Dashboard.
3. **Bảo mật tuyệt đối nhật ký hệ thống (Zero Sensitive Logging)**:
   - Không ghi bất kỳ nội dung bài viết, tệp âm thanh, transcript hoặc khóa API (`Ai:ServiceKey`, `OPENAI_API_KEY`) vào console log / application log.

---

### E. Giao diện người dùng & Polling an toàn không innerHTML
1. **Giao diện đa trạng thái**:
   - Hiển thị thanh đếm hạn mức hôm nay: `@Model.DailyQuotaUsed / @Model.DailyQuotaLimit lượt`.
   - Khi hết hạn mức: nút nộp bài và thu âm bị vô hiệu hóa kèm thông báo cảnh báo rõ ràng.
   - Thẻ chuyển đổi tab: Writing Coach, Speaking Coach, Lịch sử đánh giá (`/Coach/History`).
2. **Giao diện chi tiết công việc (`/Coach/Job/{id}`)**:
   - Hiển thị theo trạng thái: Pending (Đang chờ), Processing (Đang phân tích), Succeeded (Kết quả chi tiết), Failed (Thông báo lỗi trung thực).
   - Tự động polling cập nhật khi công việc đang chạy; tự động dừng khi có kết quả hoặc thất bại.
3. **Phân trang lịch sử theo chủ sở hữu (`/Coach/History`)**:
   - Phân trang 10 công việc/trang, chỉ hiển thị bài làm của chính học viên đang đăng nhập.
   - Kiểm tra quyền sở hữu nghiêm ngặt: học viên khác truy cập trả về `403 Forbidden`.
4. **An toàn bảo mật JavaScript (`site.js`)**:
   - Tuyệt đối **không sử dụng `innerHTML`** để hiển thị kết quả từ JSON.
   - Toàn bộ kết quả, phản hồi và thông báo lỗi được gán qua `textContent` và cấu trúc DOM an toàn.
   - Bảo toàn logic dọn dẹp microphone stream, hủy bỏ animation frame và giải phóng tài nguyên MediaRecorder.

---

### F. Khởi động SQL Server an toàn & Kiểm tra độ sẵn sàng (Production Safety & Health Readiness)
1. **Tắt tự động chạy migration trên SQL Server Production**:
   - Thiết lập mặc định `Database:ApplyMigrations = false` cho SQL Server trong `Program.cs`.
   - Ngăn chặn việc tự ý thay đổi cấu trúc bảng trên môi trường triển khai thực tế.
   - Quản trị viên sử dụng script SQL idempotent sau khi đã sao lưu dữ liệu.
2. **Lược đồ SQLite cục bộ tự túc & bảo toàn dữ liệu**:
   - `SqliteDevelopmentSchemaUpdater` tự động sinh bảng `CoachJobs` và `CoachQuotaSlots` cùng các chỉ mục tương ứng qua `CREATE TABLE IF NOT EXISTS` trong môi trường Development, bảo toàn 100% dữ liệu cũ.
3. **Endpoint kiểm tra độ sẵn sàng không lộ bí mật (`/health/ready`)**:
   - Kiểm tra kết nối cơ sở dữ liệu (`CanConnectAsync`).
   - Kiểm tra tính hợp lệ của cấu hình URL AI mà không in ra bất kỳ chuỗi kết nối, mật khẩu, khóa bí mật hay đường dẫn nội bộ nào.
4. **Ràng buộc an toàn cấu hình AI tại biên hoạt động**:
   - Môi trường Production: Bắt buộc cấu hình `Ai:BaseUrl` sử dụng giao thức bảo mật `HTTPS`.
   - Môi trường Development: Chỉ cho phép giao thức `HTTP` với địa chỉ loopback (`localhost`, `127.0.0.1`, `::1`).
   - Danh sách endpoint hoạt động được kiểm soát chặt chẽ bằng whitelist nội bộ (`writing`, `speaking/text`, `speaking/audio`), từ chối mọi đầu vào endpoint tùy ý từ phía client.

---

### G. Kiểm tra nghiêm ngặt phía dịch vụ Python AI (`services/EnglishFun.Ai/`)
1. **Kiểm soát tính hữu hạn của điểm số**:
   - Kiểm tra `math.isnan()` và `math.isinf()`. Điểm số bắt buộc nằm trong khoảng `[0.0, 9.0]`.
2. **Giới hạn số lượng nhận xét**:
   - Ràng buộc `feedback: list[Correction] = Field(max_length=50)`. Từ chối các phản hồi vượt quá 50 mục nhận xét.
3. **Kiểm tra chuẩn CEFR**:
   - Bắt buộc thuộc tập hợp `Literal["A1", "A2", "B1", "B2", "C1", "C2"]`.
4. **Bổ sung bài kiểm tra trong `test_ai.py`**:
   - Kiểm thử từ chối điểm NaN, điểm âm, điểm > 9, nhận xét > 50 mục, và CEFR không đúng chuẩn.

---

## 2. Danh sách tệp tin đã tạo mới và chỉnh sửa

### Tệp thực thể (Entities) mới:
1. [EnglishFun.Web/Models/Entities/CoachJob.cs](EnglishFun.Web/Models/Entities/CoachJob.cs)
2. [EnglishFun.Web/Models/Entities/CoachQuotaSlot.cs](EnglishFun.Web/Models/Entities/CoachQuotaSlot.cs)

### Tệp ViewModel mới & Cập nhật:
3. [EnglishFun.Web/Models/ViewModels/CoachJobViewModels.cs](EnglishFun.Web/Models/ViewModels/CoachJobViewModels.cs)
4. [EnglishFun.Web/Models/ViewModels/CoachInput.cs](EnglishFun.Web/Models/ViewModels/CoachInput.cs) (Bổ sung thuộc tính `Nonce`)
5. [EnglishFun.Web/Models/ViewModels/CoachPageModel.cs](EnglishFun.Web/Models/ViewModels/CoachPageModel.cs) (Bổ sung tham số hạn mức `DailyQuotaLimit`, `DailyQuotaUsed`)

### Tệp Dịch vụ (Services) & Xử lý nền:
6. [EnglishFun.Web/Services/CoachQueueService.cs](EnglishFun.Web/Services/CoachQueueService.cs)
7. [EnglishFun.Web/Services/CoachWorker.cs](EnglishFun.Web/Services/CoachWorker.cs)
8. [EnglishFun.Web/Services/CoachService.cs](EnglishFun.Web/Services/CoachService.cs) (Xác thực ranh giới URL HTTPS/loopback, kiểm tra nghiêm ngặt kết quả CEFR/NaN/Oversized, hỗ trợ đọc file âm thanh từ đĩa)

### Tệp Điều khiển (Controllers) & Đăng ký hệ thống:
9. [EnglishFun.Web/Controllers/CoachController.cs](EnglishFun.Web/Controllers/CoachController.cs) (Hỗ trợ xếp hàng bài viết/âm thanh, kiểm soát hạn mức, endpoint `/Coach/Job/{id}`, `/Coach/Status/{id}`, `/Coach/History`)
10. [EnglishFun.Web/Data/AppDbContext.cs](EnglishFun.Web/Data/AppDbContext.cs) (Bổ sung `CoachJobs`, `CoachQuotaSlots`, cấu hình chỉ mục duy nhất và `Version` concurrency token)
11. [EnglishFun.Web/Program.cs](EnglishFun.Web/Program.cs) (Đăng ký `CoachQueueService`, `CoachWorker`, tắt auto-migration SQL Server mặc định, thêm `/health/ready`)
12. [EnglishFun.Web/appsettings.json](EnglishFun.Web/appsettings.json) (Bổ sung cấu hình mẫu cho `Coach` và `ApplyMigrations: false`)

### Giao diện Razor (Views) & JavaScript:
13. [EnglishFun.Web/Views/Coach/Index.cshtml](EnglishFun.Web/Views/Coach/Index.cshtml) (Thêm thanh hạn mức hôm nay, truyền nonce, khóa form khi hết hạn mức, liên kết lịch sử)
14. [EnglishFun.Web/Views/Coach/Job.cshtml](EnglishFun.Web/Views/Coach/Job.cshtml) (Hiển thị chi tiết công việc, polling trạng thái, hiển thị snapshot bền vững)
15. [EnglishFun.Web/Views/Coach/History.cshtml](EnglishFun.Web/Views/Coach/History.cshtml) (Danh sách lịch sử phân trang theo chủ sở hữu)
16. [EnglishFun.Web/wwwroot/js/site.js](EnglishFun.Web/wwwroot/js/site.js) (Xử lý nộp âm thanh vào hàng đợi, polling an toàn không innerHTML, làm mới nonce)

### Tệp Dịch vụ Python AI & Kiểm thử:
17. [services/EnglishFun.Ai/main.py](services/EnglishFun.Ai/main.py)
18. [services/EnglishFun.Ai/test_ai.py](services/EnglishFun.Ai/test_ai.py)

### Tệp Kịch bản Cơ sở dữ liệu & Cấu hình mẫu:
19. `EnglishFun.Web/Data/Scripts/through-r4.sql` (EF Core tạo sau khi Codex rà soát)
20. [appsettings.Production.json.example](appsettings.Production.json.example)

### Tệp Kiểm thử Tự động (Tests):
21. [EnglishFun.Tests/CoachQueueHttpTests.cs](EnglishFun.Tests/CoachQueueHttpTests.cs) (Bộ kiểm thử tích hợp chuyên sâu cho queue, nonce idempotency, quota boundary, cross-owner cookie redirect, CSRF, mock mode, fail closed, NaN/out-of-range, lease recovery, retry exhaustion, audio duplicate race cleanup, token expiry/forgery negative tests, secret exclusion)
22. [EnglishFun.Tests/SqliteSchemaUpdaterTests.cs](EnglishFun.Tests/SqliteSchemaUpdaterTests.cs) (Bổ sung kiểm chứng tự động tạo bảng `CoachJobs` và `CoachQuotaSlots`)
23. [EnglishFun.Tests/CoachTests.cs](EnglishFun.Tests/CoachTests.cs) (Cập nhật kiểm thử môi trường tường minh Development + Demo, xác thực không trả về điểm năng lực hay CEFR giả định)
24. [EnglishFun.Tests/HttpTests.cs](EnglishFun.Tests/HttpTests.cs) (Cập nhật kiểm thử mock mode với `Cefr == null`)

### Tài liệu vận hành (Documentation):
25. [docs/artifacts/R4/summary.md](docs/artifacts/R4/summary.md)
26. [docs/artifacts/R4/operator-guide.md](docs/artifacts/R4/operator-guide.md)

---

## 3. Kết quả xử lý Refactor Loop 1 (R4 Loop 1 Security & Reliability Refactor)

1. **Khắc phục kiểm thử tích hợp Cookie Forbid (`CrossOwnerStatusAndJobViewReturnsForbidden`)**:
   - Trong ASP.NET Core Cookie Authentication, `Forbid()` sinh chuyển hướng `302 Found` tới `/Account/Denied`, sau đó trang `/Account/Denied` trả mã `403 Forbidden`. Test đã được hiệu chỉnh kiểm tra chuỗi chuyển hướng và mã 403 cuối cùng, bảo đảm kiểm soát truy cập chéo chủ sở hữu chặt chẽ.
2. **Chế độ Demo trung thực & Loại bỏ hoàn toàn điểm năng lực giả định**:
   - `CoachResult.Cefr` được chuyển thành nullable (`string? Cefr`).
   - Chế độ mock demo thiết lập `Cefr = null`, `EstimatedBand = null` và toàn bộ điểm thành phần (`grammar`, `vocabulary`, `coherence`, `pronunciation`, `fluency`) là `null`.
   - Giao diện người dùng và JavaScript hiển thị rõ ràng huy hiệu "Minh họa quy tắc (Không đo điểm / Không cấp CEFR)".
   - Điều kiện demo yêu cầu tường minh `IHostEnvironment.IsDevelopment()` và `Database:Demo == true`; `null` môi trường bắt buộc fail-closed.
3. **Làm sạch thông điệp lỗi & Bảo mật nhật ký (Safe Error Sanitization & Type-Only Logging)**:
   - `CoachWorker` thay thế việc gán `ex.Message` trực tiếp cho `failureMessage` bằng bảng ánh xạ thông điệp an toàn chuẩn hóa.
   - Nhật ký hệ thống chỉ ghi lại `ex.GetType().Name`, triệt tiêu hoàn toàn nguy cơ lộ đường dẫn tệp tin, khóa bí mật, chuỗi kết nối hoặc PII của người dùng.
4. **Khắc phục xung đột tệp âm thanh trùng lặp (Audio Staging Race Resolution)**:
   - Trong `CoachQueueService.SubmitAudioJobAsync`, nếu công việc trả về từ `ReserveQuotaAndCreateJobAsync` có ID khác với ID tạm thời `tempJobId` (do race condition cùng nonce), tệp âm thanh tạm đã lưu trên đĩa sẽ được xóa ngay lập tức và ghi log nếu thao tác xóa gặp sự cố.
5. **Bảo vệ mã định danh giao dịch (Protected User-Bound Nonce Token)**:
   - Triển khai tạo và giải mã token nonce được mã hóa qua `IDataProtectionProvider`, gắn chặt với `userId` và thời hạn hiệu lực 30 phút.
   - Từ chối token rỗng, giả mạo, hết hạn hoặc thuộc sở hữu của người dùng khác.
6. **Hoàn thiện chính sách lưu giữ dữ liệu 7 ngày (Complete 7-Day Content Retention)**:
   - `PruneExpiredContentAsync` dọn sạch cả `ResultJson` (chứa transcript và văn bản viết lại) cùng với `InputText` và `AudioRelativePath`.
   - Chỉ đánh dấu `CleanedAtUtc` khi việc xóa tệp vật lý thành công.
   - Thứ tự xử lý của Worker: lưu trạng thái cuối (`Succeeded`/`Failed`) vào CSDL trước, sau đó mới xóa tệp âm thanh; bảo toàn tệp nếu công việc cần thử lại (retry).
7. **Hiển thị CEFR trong lịch sử chỉ dành cho bài live**:
   - Khắc phục sự sai lệch viết hoa chữ cái ("Cefr" vs "cefr") trong snapshot JSON.
   - Chỉ hiển thị cấp độ CEFR khi bài làm được đánh giá từ mô hình trực tiếp (`mode == "live"`).

---

## 4. Các điểm chờ kiểm tra tiếp theo (Pending Checks & Limitations)

1. **Biên dịch Release & Kiểm thử tự động**:
   - Chờ Codex thực hiện lệnh build cấu hình Release (`dotnet build EnglishFun.sln -c Release`).
   - Chờ Codex chạy bộ kiểm thử `dotnet test EnglishFun.sln -c Release`.
   - Bộ kiểm thử mới trong `CoachQueueHttpTests.cs` được thiết kế hoàn toàn cách ly (`TestEnvironmentScope`, mock HttpMessageHandler, không gọi mạng ngoài hay dịch vụ tốn phí).
2. **Sinh Migration EF Core**:
   - Codex sẽ chạy lệnh:
     ```shell
     dotnet ef migrations add AddR4CoachQueueAndQuotas --project EnglishFun.Web --startup-project EnglishFun.Web
     dotnet ef migrations script 20261107073824_AddR3PracticeAndAccounts --idempotent --project EnglishFun.Web --startup-project EnglishFun.Web --output EnglishFun.Web/Data/Scripts/through-r4.sql
     ```
   - Không tự ý sửa tay tệp snapshot hoặc migration.
3. **Cơ sở dữ liệu SQL Server cá nhân**:
   - Giữ nguyên cấu hình `Database:ApplyMigrations = false`. Tuyệt đối không chạy `database update` lên SQL Server cá nhân.
4. **Hàng đợi R2-FIX1**:
   - `R2-FIX1` tiếp tục duy trì trạng thái queued để tích hợp cùng R5 theo đúng chỉ đạo.
