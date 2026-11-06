# Kết nối SQL Server trên máy bằng Windows Authentication

Instance được người dùng xác nhận qua SSMS: `DESKTOP-FFS6P5A\SQLEXPRESS01`. Database riêng của dự án: `DACN_CNTT_KTB`.

## Khởi chạy

1. Đảm bảo SSMS đang kết nối được tới instance trên bằng Windows Authentication.
2. Đóng backend cũ trên cổng 4000 nếu đang chạy. Nháy đúp **KET-NOI-SQLSERVER.cmd** ở thư mục dự án. Không cần Docker và không yêu cầu nhập/gửi mật khẩu SQL.
3. Tệp kiểm tra đăng nhập Windows, tạo database dự án nếu chưa có, tạo cấu hình `backend-core/.env.sqlserver`, sinh client SQL Server, tạo bảng và seed dữ liệu. Không xóa database, reset dữ liệu hoặc dùng `--accept-data-loss`. Không ghi đè .env PostgreSQL.
4. Khi thấy PASS, cửa sổ tiếp tục chạy backend. Mở **MO-WEB.cmd**, vào http://localhost:3000, chọn Live API và đăng ký tài khoản học viên.
5. Trong SSMS: Refresh mục Databases, mở DACN_CNTT_KTB → Tables. Có thể xem các bảng dbo.User, dbo.Course, dbo.Lesson, dbo.Question, dbo.UserProgress và dbo.PlacementTestResult. Mật khẩu ứng dụng được hash, không lưu dạng rõ.
6. Mở http://localhost:4000/api/health: mong đợi `{"status":"ok"}`. Đăng ký, làm test đầu vào, hoàn thành bài học rồi tải lại trang/đăng nhập lại để kiểm tra lưu dữ liệu thực. Dùng tài khoản Student vào /admin phải bị từ chối.

## Nếu SSMS kết nối được nhưng script không kết nối được

**Bản sửa lỗi P1001:** launcher hiện dò cổng TCP đang hoạt động qua SQL Server, kiểm tra lại bằng sqlcmd qua TCP rồi mới cập nhật duy nhất DATABASE_URL trong .env.sqlserver. Không mặc định cổng 1433, không thay mật khẩu/khóa đã tạo. Nếu chưa có TCP listener, script dừng trước bước tạo bảng.

Nếu hiện thông báo **TCP setup is required**:

1. Mở **SQL Server Configuration Manager** từ Start.
2. Vào **SQL Server Network Configuration → Protocols for SQLEXPRESS01**.
3. Nếu **TCP/IP** đang Disabled, nhấp phải → **Enable**.
4. Vào **SQL Server Services**, nhấp phải **SQL Server (SQLEXPRESS01)** → **Restart**. Thao tác này ngắt các kết nối SQL đang mở; lưu công việc SQL trước.
5. Chạy lại KET-NOI-SQLSERVER.cmd. Không cần đổi sang cổng 1433 hoặc bật SQL Authentication; launcher dò cổng được cấp sau restart.

Nếu TCP/IP đã bật nhưng không có listener, kiểm tra tab **IP Addresses** và cấu hình Listen All/địa chỉ đang bật với quản trị SQL. Không tự mở firewall hoặc công khai cổng ra Internet để sửa lỗi kết nối local.

Nguồn: https://learn.microsoft.com/en-us/sql/database-engine/configure-windows/enable-or-disable-a-server-network-protocol và https://learn.microsoft.com/en-us/sql/relational-databases/system-dynamic-management-objects/sys-dm-tcp-listener-states-transact-sql

- Kiểm tra đúng tên instance SQLEXPRESS01 và Windows account có quyền mở/tạo database dự án. Khi tạo DB bị từ chối, nhờ tài khoản quản trị SQL cấp quyền phù hợp hoặc tạo database giúp; không cần gửi mật khẩu cho AI.
- SSMS/sqlcmd có thể kết nối bằng Shared Memory, trong khi bộ kết nối ứng dụng cần TCP/IP. Nếu lỗi `Server not found`, `P1001`, timeout hoặc lỗi SQL Browser, mở SQL Server Configuration Manager → SQL Server Network Configuration → Protocols for SQLEXPRESS01 để kiểm tra TCP/IP. Nếu cần bật hoặc khởi động lại dịch vụ, thực hiện theo quản trị máy của bạn vì việc này có thể ngắt các kết nối SQL đang mở.
- Nếu đã biết cổng TCP của instance, có thể thay phần host trong `backend-core/.env.sqlserver` thành `sqlserver://localhost:CONG;database=DACN_CNTT_KTB;integratedSecurity=true;trustServerCertificate=true;connectTimeout=10`. Không đoán cổng 1433: SQL Express có thể dùng cổng động.
- Khi bạn sửa DATABASE_URL để dùng cổng TCP, launcher vẫn kiểm tra bước đầu bằng tên instance với sqlcmd; nếu bước đó lỗi hãy giữ lại thông báo để xác định nguyên nhân, không đổi sang SQL Authentication hoặc bật Mixed Mode chỉ để thử.
- `trustServerCertificate=true` chỉ dành cho instance local này và chứng chỉ tự ký. Không dùng cấu hình local để triển khai production.

## Chi tiết tương thích và phạm vi kiểm chứng

PostgreSQL tiếp tục dùng Prisma 7 hiện có. SQL Server dùng client Prisma 6 riêng tại backend-core/sqlserver để hỗ trợ Windows Integrated Security bằng native engine; không truyền mật khẩu Windows cho Node. Hai bộ client có lockfile riêng.

Các trường JSON được lưu ở NVARCHAR(MAX) trong SQL Server và được codec chuyển đổi tại biên database; API và frontend tiếp tục nhận JSON. Foreign keys SQL Server dùng NoAction để tránh giới hạn multiple cascade paths. Chặn xóa câu hỏi đã dùng qua kiểm tra lịch sử tương thích hai DB.

Đã xác minh: SQL schema validate, generate native client, load client; 12 kiểm thử backend (4 kiểm thử codec SQL Server); audit connector không còn cảnh báo đã biết tại thời điểm cài; launcher PowerShell qua parse. Chưa xác minh truy vấn/tạo bảng/seed trên SQL Server của người dùng: lệnh kết nối read-only trong phiên công cụ không tìm thấy instance. PASS trong launcher của người dùng mới là bằng chứng kết nối thật.

AI và Redis là các dịch vụ riêng: launcher SQL Server chưa khởi chạy chúng. Backend dùng ranking từ DB khi không cấu hình Redis. Các trang chấm AI cần ai-service chạy riêng với AI_SERVICE_KEY khớp .env.sqlserver; nếu chưa chạy, API phải báo chưa sẵn sàng, không giả kết quả live.

Tài liệu nhà cung cấp: https://www.prisma.io/docs/orm/v6/overview/databases/sql-server
