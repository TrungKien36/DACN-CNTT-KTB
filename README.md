# EnglishFun — bản bàn giao MVC

EnglishFun là ứng dụng tự học tiếng Anh bằng ASP.NET Core MVC (.NET 10), Razor Views và Entity Framework Core. Solution `EnglishFun.sln` mở trực tiếp bằng Visual Studio. Bản demo chạy độc lập với SQLite; SQL Server, SMTP và dịch vụ AI là cấu hình tùy chọn. Đây là **bản chạy và nghiệm thu cục bộ**, chưa triển khai công khai.

## Chức năng

- Học viên: tạo tài khoản, đăng nhập/đăng xuất, hồ sơ, đổi/khôi phục mật khẩu (Gmail SMTP thật qua `user-secrets` hoặc xem trước cục bộ); kiểm tra đầu vào CAT 12 câu (ngân hàng 72 câu độc lập cho 6 cấp độ A1–C2, chống trùng cả `QuestionId` lẫn khóa nội dung chuẩn hóa) + chế độ **Kiểm tra nâng cao (B2–C2)** fast-track 20 giây/câu kèm chống đoán mò; lộ trình A1/B1/B2/C1 (4 khóa học, 12 bài học); bài học năm dạng câu hỏi; XP, Tim (hồi 1 tim/30 phút), Streak và bảng xếp hạng tuần.
- Game hóa mở rộng (tuần 8–9): **Nhiệm vụ hằng ngày** (Daily Quests), 5 bậc Rank & 8 huy hiệu thành tích; mini-game **Đua từ 60 giây** (`/Game`, bảng xếp hạng riêng độc lập với XP); **Ví Xu & Cửa hàng vật phẩm** (`/Shop`, bảng `UserWallets` tách 1-1 khỏi `Users`, hỗ trợ mua Hồi đầy tim, Đóng băng chuỗi Streak, Lượt AI Coach thêm, Hộp XP bí ẩn).
- Từ vựng **75 từ** (gồm nhóm C1/C2 học thuật), sổ từ cá nhân, tra từ nhanh nháy đúp và ôn tập cách quãng SRS (SM-2); ngữ pháp 8 chủ điểm với 24 câu; luyện **7 bộ đề** (84 câu trắc nghiệm): 3 bộ đề nền tảng A1/B1/B2 và 4 bộ đề **tự biên soạn mô phỏng cấu trúc & độ khó chuẩn TOEIC (ETS 2024–2025) / IELTS Academic (Cambridge 18–19)**, xem lịch sử và giải thích chi tiết sau khi nộp. Điểm số chỉ đánh giá nội bộ, không thay thế chứng chỉ chính thức.
- Coach & Roleplay: Writing, Speaking dạng văn bản và **thu âm trực tiếp trên trình duyệt** (chuyển sang WAV mono 16 kHz, nhận dạng giọng nói Windows Offline STT `en-US` kèm lọc độ tin cậy `Confidence >= 0.45`); gửi bài qua hàng đợi `CoachWorker` có hạn mức ngày, xem trạng thái/kết quả đã lưu và lịch sử riêng theo tài khoản. Hỗ trợ 12 chủ đề chuẩn hóa (`CoachTopics`).
- Quản trị: khóa học, bài học, câu hỏi, từ vựng, ngữ pháp, bộ đề luyện thi (`/AdminPractice`), xuất/nhập hàng loạt JSON. Quyền được kiểm tra ở máy chủ.
- Khi dùng **Ollama local (`qwen3.5:4b`)**, kết quả Coach & Roleplay được chấm trực tiếp miễn phí (vẫn chỉ là ước lượng học tập, không phải chứng chỉ khảo thí). Nếu không cấu hình AI/Ollama, chế độ Demo đưa gợi ý **minh họa theo quy tắc**, không cấp CEFR hay transcript giả.

Nội dung được tự biên soạn cho bản thử. Bố cục lộ trình tham khảo cách tổ chức trải nghiệm học trên Nhai TOPIK; không sử dụng thương hiệu, bài học hay tài sản của website đó.

## Cấu trúc source

| Đường dẫn | Vai trò |
| --- | --- |
| `EnglishFun.Web/Controllers` | Điều hướng HTTP, phân quyền, xác thực form |
| `EnglishFun.Web/Models/Entities` | Thực thể dữ liệu, mỗi loại một file |
| `EnglishFun.Web/Models/ViewModels` | Dữ liệu nhập và hiển thị |
| `EnglishFun.Web/Services` | Quy tắc học tập, ôn tập, thi, tài khoản, Coach |
| `EnglishFun.Web/Data` | DbContext, seed, migration và SQL triển khai |
| `EnglishFun.Web/Views`, `wwwroot` | Razor, CSS và JavaScript |
| `EnglishFun.Tests` | Kiểm thử nghiệp vụ và HTTP với SQLite riêng |
| `services/EnglishFun.Ai` | Dịch vụ FastAPI tùy chọn |
| `tools/windows` | Công cụ hỗ trợ chạy bản demo và kiểm thử |
| `docs` | Tiêu chí nghiệm thu, kiến trúc, chức năng và bằng chứng R1–R5 |

## Chạy bản demo

Yêu cầu .NET SDK 10 và Visual Studio hỗ trợ .NET 10. Mở `EnglishFun.sln`, đặt `EnglishFun.Web` làm Startup Project, chọn profile **Demo**, chạy Ctrl+F5. Trang mặc định là `http://localhost:5080`; nút **Học viên** và **Quản trị demo** đăng nhập tài khoản mẫu mà không cần mật khẩu mặc định. Demo tạo SQLite và khóa bảo vệ trong `EnglishFun.Web/App_Data`; dữ liệu học được giữ sau khi đóng ứng dụng. Có thể dùng `tools/windows/CHAY-DEMO.cmd` từ thư mục solution.

Chạy dòng lệnh:

```powershell
dotnet restore EnglishFun.sln
dotnet run --project EnglishFun.Web --launch-profile Demo
```

Để thử trên SQLite **riêng** và không dùng dữ liệu demo hiện có, đặt `Database__Provider=Sqlite`, `Database__Demo=true`, `Database__DataDirectory` là một thư mục trống ngoài source rồi khởi động web ở Development. Chế độ demo không cần SQL Server, SMTP hoặc API key. Thư mục dữ liệu riêng cũng chứa khóa Data Protection, mail preview và âm thanh tạm.

## SQL Server

Source không chứa chuỗi kết nối cá nhân. Tạo `EnglishFun.Web/appsettings.Local.json` (đã được bỏ qua khi đóng gói), hoặc dùng User Secrets/biến môi trường:

```json
{
  "Database": { "Provider": "SqlServer", "Demo": false, "ApplyMigrations": false },
  "ConnectionStrings": {
    "EnglishFun": "Server=YOUR_SERVER;Database=EnglishFun;Integrated Security=True;Encrypt=True;TrustServerCertificate=False"
  }
}
```

Chạy profile **SQL Server** (hoặc file khởi chạy nhanh `tools/windows/CHAY-SQLSERVER.cmd`) chỉ sau khi bạn đã chọn database đích, sao lưu và xem xét script. Mặc định ứng dụng **không tự áp dụng migration lên SQL Server**. Tài liệu `SQLSERVER.md` giải thích quyền và quy trình; script idempotent mới nhất là `EnglishFun.Web/Data/Scripts/through-w9-shop.sql` (9 migration, 31 bảng gồm `__EFMigrationsHistory`). Không chạy script này trên database cũ hoặc database cá nhân khi chưa kiểm tra. Các công cụ `tools/windows/KET-NOI-SQLSERVER.*` chỉ giúp chuẩn bị kết nối; xem nội dung và cấu hình đích trước khi chạy.

Tài khoản SQL Server mới đăng ký là học viên. Khởi tạo Admin bằng User Secrets `Admin:Email` và `Admin:Password` tại máy triển khai; xóa các secret khởi tạo sau khi đăng nhập thành công. Không đưa mật khẩu vào source.

## Email và AI thật

Khôi phục mật khẩu hỗ trợ gửi email HTML thật qua **Gmail SMTP** (App Password lưu trong `dotnet user-secrets` với các khóa `Smtp:Host`, `Port`, `EnableSsl`, `Username`, `Password`, `From` — không commit vào source). Khi chưa cấu hình hoặc bật `Smtp:UsePreview=true` tại Development, hệ thống lưu bản xem trước trong `DataDirectory/mail-previews`.

Web hỗ trợ gọi trực tiếp **Ollama local (`qwen3.5:4b`, `http://127.0.0.1:11434/api/chat`)** cho cả chế độ SQLite Demo lẫn SQL Server để chấm Writing/Speaking, phát hiện lạc đề và hội thoại Roleplay 2 chiều hoàn toàn miễn phí. Ngoài ra web vẫn giữ cầu nối `Ai:BaseUrl` / `Ai:ServiceKey` tới `services/EnglishFun.Ai` (FastAPI) khi cấu hình microservice ngoài. Khi gọi dịch vụ AI qua HTTP, phản hồi được giới hạn 100 KB; trong Production URL AI phải là HTTPS. Với bài nói thu âm trên trình duyệt, `CoachService` dùng Windows Offline STT (`System.Speech`, `en-US`) và lọc bỏ đoạn có `Confidence < 0.45`. Xem `docs/AI.md` và `docs/artifacts/R4/operator-guide.md`.

## Kiểm thử

```powershell
dotnet build EnglishFun.sln -c Release
dotnet test EnglishFun.Tests/EnglishFun.Tests.csproj -c Release
cd services/EnglishFun.Ai
py -3.12 -m pytest test_ai.py -q
```

HTTP tests dùng SQLite tạm độc lập, chặn gọi AI ngoài và không áp dụng migration lên SQL Server. Hiện tại toàn bộ **141 test xUnit**, **2 test JavaScript** (`node EnglishFun.Tests/js/audio-nonce.test.cjs`, `node EnglishFun.Tests/js/coach-polling.test.cjs`) và **10 test Python** (`py -3.12 -m pytest services/EnglishFun.Ai/test_ai.py -q`) đều vượt qua; kết quả build Release đạt 0 warning, 0 error. Bằng chứng các giai đoạn trước nằm trong `docs/artifacts/R1` đến `R5` và `docs/artifacts/AUDIT-2026-11-07`; kịch bản thủ công và giới hạn ở `docs/KIEM-THU.md`. Kiểm tra ứng dụng trên desktop và chiều rộng 360px. Kết quả build không thay cho nghiệm thu chức năng.

## Dữ liệu, bảo mật và giới hạn

Ứng dụng kiểm tra quyền chủ sở hữu, chống CSRF, xác thực dữ liệu, mã gửi trùng, phiên đăng nhập sau đổi mật khẩu và hạn mức Coach. Dữ liệu bài Coach, kết quả và audio có lịch dọn; xem chính sách trong tài liệu vận hành trước khi triển khai. Dữ liệu demo là dữ liệu cục bộ, tách khỏi SQL Server cá nhân. Gói bàn giao không chứa `bin/obj`, SQLite, khóa, email preview hoặc `appsettings.Local.json`.

Năng lực học và điểm Coach là ước lượng dựa trên bộ câu hỏi/mô hình được cấu hình, không tương đương kỳ thi chính thức. Bản này chưa được thử tải lớn, microphone thật trên nhiều thiết bị, SQL Server cá nhân, SMTP thật hoặc dịch vụ AI có trả phí; chưa có tên miền và chưa vận hành công khai.

