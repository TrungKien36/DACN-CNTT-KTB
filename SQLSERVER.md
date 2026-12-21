# SQL Server cho EnglishFun MVC

Bản demo dùng SQLite độc lập. SQL Server chỉ được dùng khi bạn chọn profile **SQL Server** và tự cấu hình database đích. Trong đợt nghiệm thu này **không kết nối, thay đổi cấu trúc hoặc xóa dữ liệu SQL Server cá nhân**.

## Chuẩn bị

1. Sao lưu database đích và kiểm tra quyền của tài khoản chạy ứng dụng.
2. Tạo `EnglishFun.Web/appsettings.Local.json` hoặc User Secrets, không đưa vào source/ZIP:

```json
{
  "Database": { "Provider": "SqlServer", "Demo": false, "ApplyMigrations": false },
  "ConnectionStrings": {
    "EnglishFun": "Server=YOUR_SERVER;Database=EnglishFun;Integrated Security=True;Encrypt=True;TrustServerCertificate=False"
  }
}
```

3. Xem `EnglishFun.Web/Data/Scripts/through-w9-shop.sql`. Đây là script idempotent mới nhất sinh từ **9 EF Core migrations** (đến tuần 9 — `20261209170000_AddCoinsAndGamificationShop`, tạo đủ **31 bảng** gồm `__EFMigrationsHistory`), dùng để áp dụng cấu trúc vào **database đã chọn** sau sao lưu. Chạy tường minh trong SSMS hoặc `sqlcmd` theo quy trình của bạn. Script tạo bảng và chỉ mục mới, không được nhắm vào database dự án Node cũ.
4. Khởi chạy nhanh bằng `tools/windows/CHAY-SQLSERVER.cmd` hoặc chọn profile **SQL Server** trong Visual Studio rồi Ctrl+F5. Mặc định `Database:ApplyMigrations=false`; ứng dụng không tự chạy migration SQL Server khi khởi động.

Các migration nguồn ở `EnglishFun.Web/Data/Migrations`. Nếu môi trường phát triển riêng muốn tự áp dụng migration, đặt `Database:ApplyMigrations=true` **chỉ sau khi bạn đã sao lưu, kiểm tra database đích và chấp thuận thao tác**. Cấu hình này không được bật mặc định trong gói bàn giao.

`TrustServerCertificate=True` chỉ dành cho thử cục bộ với chứng chỉ tự ký. Khi triển khai, dùng chứng chỉ hợp lệ và `TrustServerCertificate=False`. Không lưu mật khẩu SQL trong file nguồn.

## Admin đầu tiên

Tài khoản tự đăng ký luôn là học viên. Với database mới, dùng User Secrets ở máy chạy web:

```powershell
dotnet user-secrets set "Admin:Email" "admin@example.invalid" --project EnglishFun.Web
dotnet user-secrets set "Admin:Password" "<mật khẩu riêng tối thiểu 12 ký tự>" --project EnglishFun.Web
```

Sau khi đăng nhập Admin thành công, xóa hai secret khởi tạo. Không nâng quyền tài khoản học viên đã tồn tại. Trong Production, dùng kho bí mật của máy chủ thay cho User Secrets.

## Sự cố thường gặp

- Không kết nối: kiểm tra tên server/instance, TCP và quyền Windows/SQL của tiến trình web.
- Không tìm thấy bảng: script migration chưa được áp dụng trên đúng database.
- `Login failed`: kiểm tra tài khoản và quyền trên database đã chọn.
- Bản demo cần chạy độc lập: chọn profile **Demo**, dùng SQLite trong `App_Data`.
- Cổng web bị chiếm: dừng đúng tiến trình đang dùng cổng; không đổi cấu hình dữ liệu để xử lý lỗi cổng.

Các công cụ `tools/windows/KET-NOI-SQLSERVER.cmd` / `.ps1` giúp khảo sát kết nối trên máy người dùng, và `tools/windows/CHAY-SQLSERVER.cmd` giúp khởi chạy nhanh ứng dụng ở chế độ SQL Server. Hãy xem script và cấu hình đích trước khi chạy; chúng không phải bước bắt buộc cho bản demo SQLite.

