# Hướng dẫn Vận hành & Triển khai Task R4 — EnglishFun

Tài liệu này dành cho Quản trị viên hệ thống (Operator) phụ trách cấu hình, cập nhật cơ sở dữ liệu và vận hành hệ thống Coach bền vững của EnglishFun trên môi trường Production.

---

## 1. Nguyên tắc An toàn Khởi động Cơ sở dữ liệu (Production SQL Safety)

1. **Tắt tự động áp dụng Migration trên SQL Server (`Database:ApplyMigrations = false`)**:
   - Trong môi trường sản xuất (Production), ứng dụng **tuyệt đối không tự động chạy `MigrateAsync()`** khi khởi động.
   - Tránh rủi ro lock bảng, downtime đột ngột, hoặc xung đột cấu trúc dữ liệu khi nâng cấp nhiều phiên bản web đồng thời.
   - Giá trị mặc định được định cấu hình trong mã nguồn `Program.cs`:
     ```csharp
     var applyMigrations = builder.Configuration.GetValue<bool>("Database:ApplyMigrations", false);
     if (applyMigrations)
     {
         await db.Database.MigrateAsync();
     }
     ```
2. **Quy trình 3 bước cập nhật CSDL dành cho Quản trị viên**:
   - **Bước 1: Sao lưu toàn diện (Full Database Backup)**:
     ```sql
     BACKUP DATABASE [EnglishFun_Prod]
     TO DISK = N'/var/backups/sqlserver/EnglishFun_Prod_PreR4.bak'
     WITH FORMAT, INIT, NAME = N'EnglishFun_Prod Pre-R4 Backup';
     ```
   - **Bước 2: Chạy kịch bản SQL idempotent do CLI sinh ra**:
     - Quản trị viên sử dụng tệp script SQL idempotent được sinh từ EF Core CLI: `EnglishFun.Web/Data/Scripts/through-r4.sql`.
     - Script có cấu trúc kiểm tra `IF NOT EXISTS` và bọc trong transaction an toàn, bảo đảm có thể chạy lặp lại mà không gây mất dữ liệu.
     - Thực thi qua `sqlcmd` hoặc SQL Server Management Studio (SSMS):
       ```shell
       sqlcmd -S tcp:YOUR_SQL_SERVER,1433 -d EnglishFun_Prod -E -i EnglishFun.Web/Data/Scripts/through-r4.sql
       ```
   - **Bước 3: Khởi động ứng dụng và kiểm tra độ sẵn sàng**:
     - Khởi động web container / service.
     - Kiểm tra endpoint `/health/ready` (xem mục 3).

---

## 2. Bảng tham chiếu Cấu hình Hệ thống (Configuration Reference)

Tệp mẫu không chứa thông tin bí mật đã được cung cấp tại: `appsettings.Production.json.example`.

| Nhóm cấu hình | Khóa (Key) | Kiểu dữ liệu | Giá trị mặc định | Giải thích nghiệp vụ & Ràng buộc bảo mật |
| --- | --- | --- | --- | --- |
| **Database** | `Database:Provider` | string | `"SqlServer"` | Nhà cung cấp dữ liệu (`"SqlServer"` hoặc `"Sqlite"`). |
| | `Database:Demo` | boolean | `false` | Chế độ demo. Trong Production bắt buộc là `false`. |
| | `Database:ApplyMigrations` | boolean | `false` | Cho phép tự động chạy migration khi khởi động (Mặc định `false` cho SQL Server). |
| | `Database:DataDirectory` | string | `"App_Data"` | Thư mục dữ liệu cục bộ dùng lưu trữ khóa DataProtection và tệp âm thanh tạm thời. |
| **Ai** | `Ai:BaseUrl` | string | `""` | URL dịch vụ AI. **Bắt buộc HTTPS trong môi trường Production**. Cho phép HTTP loopback chỉ ở Development. |
| | `Ai:ServiceKey` | string | `""` | Khóa bí mật truyền qua header `x-service-key` đến dịch vụ AI. Không commit lên Git. |
| **Coach** | `Coach:DailyQuota` | integer | `5` | Hạn mức đánh giá tối đa mỗi học viên trong 1 ngày (UTC). Giới hạn biên: `[1 - 100]`. |
| | `Coach:ContentRetentionDays` | integer | `7` | Thời hạn lưu trữ nội dung bài viết và tệp âm thanh cục bộ trước khi tự động dọn dẹp. Mặc định 7 ngày. Giới hạn biên: `[1 - 365]`. |
| | `Coach:WorkerConcurrency` | integer | `1` | Mức độ xử lý đồng thời của hàng đợi Coach. Mặc định 1 để bảo vệ tài nguyên máy chủ. |
| | `Coach:JobTimeoutSeconds` | integer | `60` | Thời gian tối đa (timeout) cho một lần gọi đánh giá AI. Giới hạn biên: `[10 - 180]`. |
| | `Coach:MaxRetries` | integer | `3` | Số lần thử lại tối đa khi gặp sự cố tạm thời hoặc máy chủ restart trước khi đánh dấu thất bại. Giới hạn biên: `[1 - 10]`. |

---

## 3. Điểm cuối Kiểm tra Sức khỏe & Độ sẵn sàng (Health & Readiness Checks)

Hệ thống cung cấp hai endpoint giám sát không bao giờ làm rò rỉ bí mật hệ thống:

1. **Liveness Probe (`GET /health`)**:
   - Mục đích: Bộ điều phối (Kubernetes / Docker / Load Balancer) kiểm tra xem tiến trình web có đang chạy hay không.
   - Phản hồi thành công: HTTP 200 OK `{"status":"ok"}`.
   - Thất bại: HTTP 503 Service Unavailable.

2. **Readiness Probe (`GET /health/ready`)**:
   - Mục đích: Kiểm tra máy chủ đã sẵn sàng tiếp nhận lượt truy cập của học viên hay chưa.
   - Điều kiện kiểm tra:
     - Cơ sở dữ liệu phản hồi truy vấn kết nối (`db.Database.CanConnectAsync()`).
     - Cấu hình `Ai:BaseUrl` (nếu được thiết lập) phải là URI hợp lệ và bắt buộc sử dụng giao thức `HTTPS` trên môi trường Production.
   - Bảo mật: Tuyệt đối **không trả về** chuỗi kết nối, mật khẩu, khóa bí mật hay đường dẫn tệp.
   - Phản hồi thành công: HTTP 200 OK `{"status":"ready"}`.

---

## 4. Cơ chế Hàng đợi Bền vững & Phục hồi Sự cố (Queue & Lease Recovery)

1. **Tiến trình xử lý nền `CoachWorker`**:
   - Triển khai `BackgroundService` chạy liên tục, tự động claim công việc từ bảng `CoachJobs`.
   - Giới hạn xử lý tuần tự (concurrency 1) thông qua `SemaphoreSlim(1, 1)` để tránh cạn kiệt tài nguyên CPU/RAM.
2. **Khôi phục sự cố máy chủ (Expired-lease recovery)**:
   - Khi worker claim công việc, nó cấp một `LeaseToken` ngẫu nhiên và đặt thời hạn `LeaseExpiresAtUtc = now + 60s`.
   - Nếu máy chủ web bị crash, mất điện hoặc restart đột ngột giữa chừng khi công việc đang ở trạng thái `Processing`:
     - Khi hệ thống khởi động lại, worker sẽ quét các công việc có `LeaseExpiresAtUtc < now`.
     - Tự động tăng `RetryCount` lên 1 và tiến hành xử lý lại công việc.
     - Nếu đã thử lại đủ 3 lần (`RetryCount >= 3`), công việc tự động chuyển sang trạng thái `Failed` dứt khoát kèm thông điệp rõ ràng, bảo vệ hệ thống không bị kẹt vòng lặp vô hạn.

---

## 5. Chính sách Lưu trữ Dữ liệu & Dọn dẹp An toàn (Retention & Cleanup)

1. **Tệp âm thanh tải lên (`coach-audio/`)**:
   - Lưu trữ tại `{DataDirectory}/coach-audio/` với tên tệp ngẫu nhiên theo GUID.
   - Nằm ngoài thư mục `wwwroot/`, không thể bị truy cập trái phép qua HTTP static file server.
   - Worker thử xóa sau khi lưu trạng thái cuối; nếu bị khóa, đường dẫn còn trong DB để tác vụ dọn tiếp tục thử. `CleanedAtUtc` dành cho việc dọn nội dung quá hạn.
2. **Chính sách lưu trữ cục bộ 7 ngày (`Coach:ContentRetentionDays = 7`)**:
   - Nhằm tuân thủ quyền riêng tư dữ liệu và tối ưu dung lượng đĩa:
   - Các bài nộp đã hoàn thành quá 7 ngày sẽ tự động được quét dọn:
     - Xóa trường nội dung văn bản `InputText = null`.
     - Xóa snapshot kết quả `ResultJson = null` (gồm bản viết lại/transcript nếu có).
     - Xóa trường đường dẫn âm thanh `AudioRelativePath = null`.
     - Ghi nhận thời điểm dọn dẹp `CleanedAtUtc = now`.
3. **Bản ghi kiểm toán tối thiểu (`AiEvaluationLog`)**:
   - Được bảo lưu độc lập trong bảng `AiLogs` để duy trì số liệu thống kê học tập (XP, tiến độ) cho người dùng.
   - Chỉ bao gồm: `UserId`, `Kind`, `Mode`, `Cefr`, `CreatedAt`.
   - Tuyệt đối không chứa văn bản bài viết, nội dung bài nói hay khóa dịch vụ.

---

## 6. Xử lý Lỗi Thường gặp (Troubleshooting)

| Triệu chứng | Nguyên nhân khả dĩ | Biện pháp xử lý của Quản trị viên |
| --- | --- | --- |
| `/health/ready` trả về HTTP 503 | CSDL chưa khởi động hoặc `Ai:BaseUrl` dùng `http://` thay vì `https://` trên Production | Kiểm tra kết nối SQL Server và đảm bảo cấu hình URL AI bắt đầu bằng `https://`. |
| Gửi bài báo lỗi "Chưa cấu hình dịch vụ AI" | Chạy trên môi trường non-dev nhưng thiếu `Ai:BaseUrl` hoặc `Ai:ServiceKey` | Điền thông tin kết nối dịch vụ AI trong `appsettings.Production.json` hoặc biến môi trường `Ai__BaseUrl` và `Ai__ServiceKey`. |
| Bài nộp ở trạng thái `Pending` kéo dài | Tiến trình `CoachWorker` bị dừng hoặc quá tải hàng đợi | Kiểm tra log máy chủ xem worker có đang chạy; kiểm tra `Coach:WorkerConcurrency` và thời gian timeout. |
| Học viên báo lỗi "Hết hạn mức" | Học viên đã gửi đủ 5 bài đánh giá trong ngày UTC | Hạn mức được reset vào 00:00:00 UTC mỗi ngày. Quản trị viên có thể điều chỉnh `Coach:DailyQuota` nếu muốn mở rộng hạn mức toàn hệ thống. |
| Tệp âm thanh bị từ chối với mã 400 | Tệp vượt quá 10 MB hoặc định dạng không nằm trong danh sách cho phép | Yêu cầu học viên ghi âm ngắn hơn (< 60 giây) hoặc dùng định dạng chuẩn `.webm`, `.wav`, `.mp3`. |
