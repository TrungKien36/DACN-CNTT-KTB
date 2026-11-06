# EnglishFun — ASP.NET Core MVC

Ứng dụng học tiếng Anh bằng **C# / ASP.NET Core MVC trên .NET 10**: Razor Views, Entity Framework Core, xác thực cookie và SQL Server. Giao diện chạy trực tiếp từ ASP.NET; không cần Node.js, Next.js hoặc Prisma.

## Mở bằng Visual Studio

1. Dùng Visual Studio có hỗ trợ .NET 10, cài workload **ASP.NET and web development** và .NET 10 SDK.
2. Mở **EnglishFun.sln**, đặt **EnglishFun.Web** làm Startup Project.
3. Chọn profile **Demo**, nhấn **Ctrl+F5**.
4. Trình duyệt mở tại **http://localhost:5080**. Nhấn **Học viên** hoặc **Quản trị demo** để trải nghiệm.

Cách khác: chạy **CHAY-DEMO.cmd**, rồi **MO-WEB.cmd** khi cửa sổ báo máy chủ đã chạy. Lần đầu cần Internet để tải thư viện NuGet. Nếu cổng 5080 đang được dùng, dừng phiên chạy cũ trước.

Profile Demo dùng **SQLite** ở `mvc/EnglishFun.Web/App_Data/demo.db`; dữ liệu tồn tại sau khi đóng ứng dụng. Không cần SQL Server, tài khoản AI hay API key. Hai nút tài khoản mẫu chỉ có trong môi trường Development với SQLite và Demo=true. Demo có thể đăng ký tài khoản riêng. Mật khẩu được băm, không có mật khẩu quản trị mặc định.

## SQL Server trên máy

Đóng phiên Demo rồi chạy **KET-NOI-SQLSERVER.cmd**. Script kiểm tra Windows Authentication, dò cổng TCP thực tế, ghi cấu hình máy vào file bị Git bỏ qua và chạy profile SQL Server. Sau khi cấu hình, có thể chọn profile **SQL Server** trong Visual Studio và nhấn Ctrl+F5.

Bản MVC tạo **DACN_CNTT_KTB_MVC**, hoàn toàn riêng với **DACN_CNTT_KTB** của bản Node trước. EF Core tự áp dụng migration và thêm dữ liệu bài học mẫu khi khởi động. Đăng ký tài khoản mới; dữ liệu người dùng/mật khẩu bản cũ chưa được chuyển sang MVC.

Xem [SQLSERVER.md](SQLSERVER.md) để cấu hình thủ công, tạo tài khoản quản trị và xử lý lỗi kết nối. Không cần chạy Prisma. Script không thay đổi TCP/IP, firewall hoặc khởi động lại dịch vụ SQL.

## Cấu trúc MVC

```text
EnglishFun.sln
mvc/
  EnglishFun.Web/
    Controllers/          Nhận request, kiểm tra quyền, chọn View
    Models/               Entity, dữ liệu form và dữ liệu cho View
    Views/                Giao diện Razor theo từng controller
    Data/                 DbContext, seed, SQL Server migrations
    Services/             Quy tắc học tập, người dùng và AI Coach
    wwwroot/              CSS, JavaScript, favicon
    Properties/           Hai profile Demo / SQL Server
    Program.cs            Cấu hình và khởi động ứng dụng
  EnglishFun.Tests/       Kiểm thử nghiệp vụ và HTTP
sql/                      Kiểm tra listener TCP của SQL Server
ai-service/               FastAPI tùy chọn cho AI thật
docs/                     Kiến trúc và hướng dẫn nghiệm thu
```

Luồng xử lý: **trình duyệt → Controller → Service / DbContext / Model → Razor View → trình duyệt**. Thay đổi kiến trúc là chuyển sang C# và giao diện Razor, không chỉ đổi tên thư mục.

## Chức năng

- Đăng ký, đăng nhập, đăng xuất; phân quyền học viên/quản trị.
- Lộ trình cơ bản, TOEIC, IELTS; khóa bài theo thứ tự và cấp độ.
- 12 câu kiểm tra đầu vào thích ứng, không lặp câu trong cùng lượt.
- Bài học: trắc nghiệm, ghép từ, sắp xếp câu, điền từ và nghe.
- Tiến độ, XP, chuỗi ngày học, tim hồi 30 phút và ôn tập hồi tim.
- Bảng xếp hạng theo XP trong tuần.
- Writing / Speaking Coach; thu âm, sóng âm, đặt lại và dọn microphone.
- Quản trị khóa học, bài học và ngân hàng câu hỏi.

Câu hỏi mẫu và quy đổi CEFR/TOEIC/IELTS phục vụ trình diễn; chưa phải đánh giá năng lực chuẩn hóa. Luyện nói bằng văn bản không đo phát âm. Mặc định Coach dùng quy tắc minh họa và gắn nhãn rõ; không tự giả kết quả khi dịch vụ thật lỗi. Thu âm chỉ gửi để xử lý khi bạn nhấn gửi; cần cấu hình dịch vụ giọng nói để nhận transcript thật.

## AI thật (không bắt buộc)

Demo MVC không cần Python. Nếu muốn dùng AI thật, xem [docs/AI.md](docs/AI.md). Khóa chỉ nằm ở máy chủ; không đặt vào JavaScript hoặc commit lên GitHub. Dịch vụ Python cũ được giữ làm thành phần tùy chọn, giao diện và nghiệp vụ chính đều là C#.

## Kiểm thử và build

Chạy **KIEM-THU.cmd**, hoặc tại thư mục chứa solution:

```powershell
dotnet restore EnglishFun.sln
dotnet test EnglishFun.sln
dotnet build EnglishFun.sln -c Release
```

Kiểm thử dùng SQLite riêng, không truy cập hay sửa SQL Server của bạn. Xem [docs/KIEM-THU.md](docs/KIEM-THU.md) để thử bằng trình duyệt.

File chứa dữ liệu/máy cá nhân được bỏ qua: `App_Data/`, `appsettings.Local.json`, `bin/`, `obj/`, `.vs/`, `.env*`. Để chạy ở máy khác, sao chép source, mở solution và để NuGet tải thư viện.

## Bản cũ

Source Node trước khi chuyển đổi đã được lưu thành ZIP dự phòng riêng. Lịch sử Git vẫn giữ các commit cũ; không dùng các hướng dẫn Node/Prisma cũ cho bản MVC. Không tự nhập/xóa cơ sở dữ liệu cũ.
