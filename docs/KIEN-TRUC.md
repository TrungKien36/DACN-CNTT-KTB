# Kiến trúc ASP.NET Core MVC

**Model**: các entity trong Models/Entities.cs, form và view model trong Models/ViewModels.cs. EF Core ánh xạ entity vào database bằng AppDbContext.

**View**: các file Razor trong Views. Layout dùng chung chứa điều hướng, thống kê và trạng thái demo. HTML được mã hóa mặc định bởi Razor; JavaScript hỗ trợ ghép từ, sắp xếp và ghi âm.

**Controller**: Home, Account, Dashboard, Lesson, Placement, Coach, Admin. Controller xử lý HTTP, kiểm tra dữ liệu/quyền, gọi service và trả View hoặc chuyển hướng. Các POST có chống giả mạo yêu cầu.

**Service**: LearningService thực thi nghiệp vụ, LearningRules chứa quy tắc thuần, CoachService gọi dịch vụ hoặc trả demo có nhãn, CurrentUser đọc tài khoản hiện tại.

## Dữ liệu và giao dịch

- AppUser: tài khoản, role, CEFR, XP, tim, chuỗi học.
- Course → Lesson → Question: nội dung và ngân hàng kiểm tra.
- UserProgress: khóa tổng hợp user + lesson, ngăn cộng hoàn thành hai lần.
- LearningRun + LessonAttempt: lượt học và mã lần gửi, ngăn lặp yêu cầu để lấy XP/tim.
- PlacementSession + PlacementAnswer: đúng 12 câu, kiểm tra câu hiện tại và chủ sở hữu.
- XpEvent: XP theo thời gian, dùng xếp hạng tuần (mốc UTC).
- AiEvaluationLog: thông tin tổng quát của đánh giá, không lưu nội dung thu âm.

Trả lời bài học và kiểm tra đầu vào nằm trong giao dịch. AppUser có mã phiên bản kiểm tra xung đột khi cập nhật. Controller không nhận role từ đăng ký và quản trị được bảo vệ tại máy chủ.

SQLite dành cho demo cục bộ; SQL Server dành cho cấu hình thật. Cùng DbContext và nghiệp vụ, hai database độc lập. Migration SQL Server được lưu trong mã nguồn. Database Demo được tạo bằng EnsureCreated.

## Phạm vi chuyển đổi

Đã viết lại web bằng C# / Razor / EF Core. Mã Next.js, Express và Prisma được tách ra bản dự phòng. Dịch vụ AI Python chỉ là tích hợp tùy chọn, không phải điều kiện chạy web.

Chưa tự chuyển dữ liệu người dùng từ schema Prisma cũ. Ngân hàng câu hỏi mẫu, điểm minh họa và ước lượng kiểm tra đầu vào chưa được chuẩn hóa. Cookie và khóa Data Protection được lưu cục bộ ở App_Data; triển khai nhiều máy cần cấu hình kho khóa chung và HTTPS.
