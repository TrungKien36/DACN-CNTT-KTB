# Kết nối SQL Server cho bản MVC

## Tự động trên máy hiện tại

1. Đóng phiên Demo đang chạy.
2. Mở **KET-NOI-SQLSERVER.cmd** bằng tài khoản Windows đã kết nối được trong SSMS.
3. Script kiểm tra instance **DESKTOP-FFS6P5A\SQLEXPRESS01**, dò TCP, ghi file **mvc/EnglishFun.Web/appsettings.Local.json**, rồi chạy web tại **http://localhost:5080**.
4. Khi khởi động thành công, Refresh Databases trong SSMS: cơ sở dữ liệu mới là **DACN_CNTT_KTB_MVC**.

Bản MVC không dùng hay sửa **DACN_CNTT_KTB**. Nếu tài khoản Windows không được tạo database, nhờ quản trị viên tạo **DACN_CNTT_KTB_MVC** rỗng và cấp quyền phù hợp để áp dụng migration trong database đó. Không cần cấp quyền máy chủ rộng hơn cho ứng dụng.

SQL Server dùng Windows Authentication dưới tài khoản đang chạy Visual Studio/dotnet. Script không lưu mật khẩu. Script không cài phần mềm, thay đổi TCP/firewall hay restart SQL.

Đổi instance nếu dùng máy khác:

```powershell
.\KET-NOI-SQLSERVER.ps1 -Server 'TEN-MAY\TEN-INSTANCE'
```

## Cấu hình thủ công

Tạo **mvc/EnglishFun.Web/appsettings.Local.json** (file này không đưa lên Git):

```json
{
  "Database": { "Provider": "SqlServer", "Demo": false },
  "ConnectionStrings": {
    "EnglishFun": "Server=DESKTOP-FFS6P5A\\SQLEXPRESS01;Database=DACN_CNTT_KTB_MVC;Integrated Security=True;Encrypt=True;TrustServerCertificate=True"
  }
}
```

Trong Visual Studio, chọn profile **SQL Server** → Ctrl+F5. Nếu kết nối theo instance không được, dùng endpoint TCP thực tế; ví dụ lần đo trước trên máy này là **Server=tcp:127.0.0.1,62393**. Cổng động có thể đổi sau khi SQL Server khởi động lại; chạy lại script để dò. Không mặc định 1433.

**TrustServerCertificate=True** dành cho SQL Server cục bộ với chứng chỉ tự ký. Khi triển khai, dùng chứng chỉ đáng tin cậy và **TrustServerCertificate=False**.

Các migration SQL Server được lưu trong **Data/Migrations**. Ứng dụng chạy **MigrateAsync** lúc khởi động, không gọi EnsureDeleted hoặc xóa dữ liệu để đồng bộ. File **sql/initial-mvc.sql** là script tạo cấu trúc có kiểm tra lịch sử migration; chỉ áp dụng vào **DACN_CNTT_KTB_MVC**, không chạy vào database cũ.

## Tài khoản

Chế độ SQL Server không có nút đăng nhập demo. Dùng **Tạo tài khoản** để tạo học viên; không cho tự đăng ký role Admin.

Để tạo tài khoản quản trị đầu tiên, tại thư mục project Web dùng User Secrets:

```powershell
dotnet user-secrets set "Admin:Email" "email-quan-tri-cua-ban" --project mvc/EnglishFun.Web
dotnet user-secrets set "Admin:Password" "mat-khau-rieng-it-nhat-12-ky-tu" --project mvc/EnglishFun.Web
```

Thay các giá trị bằng email hợp lệ và mật khẩu riêng. Khởi động profile SQL Server một lần; sau khi xác nhận đăng nhập được thì xóa hai secret khởi tạo:

```powershell
dotnet user-secrets remove "Admin:Email" --project mvc/EnglishFun.Web
dotnet user-secrets remove "Admin:Password" --project mvc/EnglishFun.Web
```

Nếu email đã tồn tại là học viên, seed không nâng quyền tự động. Chọn một email quản trị mới. Không dùng lại hash mật khẩu của bản Node vì định dạng đã khác.

## Khi không kết nối được

- SSMS kết nối được nhưng TCP không được: kiểm tra **SQL Server Configuration Manager → SQL Server Network Configuration → Protocols for SQLEXPRESS01 → TCP/IP**. Chỉ restart đúng instance khi có thể ngắt công việc SQL khác.
- **Login failed**: kiểm tra tài khoản Windows chạy ứng dụng và quyền trên database mới.
- **Cannot open database / CREATE DATABASE permission denied**: tạo database mới trước trong SSMS hoặc nhờ người quản trị.
- **Address already in use**: dừng phiên web đang chiếm cổng 5080.
- Đã cấu hình SQL nhưng muốn demo độc lập: chọn profile **Demo**. Profile này ghi đè provider về SQLite, không tự thay đổi SQL.
- Log quan trọng là lỗi đầu tiên trước khi ứng dụng dừng. Thông báo cập nhật thư viện không phải lỗi kết nối.

Kết nối SQL Server thực tế cần được xác nhận khi chạy dưới tài khoản Windows của bạn. Kiểm thử tự động dùng SQLite riêng và không chứng minh quyền truy cập instance SQL cá nhân.
