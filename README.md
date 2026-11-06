# DACN-CNTT-KTB

Website EnglishFun - vừa học vừa chơi.

Website học tiếng Anh game hóa dùng Next.js/React/TypeScript, backend Node.js, SQL Server hoặc PostgreSQL và dịch vụ AI Python. Có hai cách chạy độc lập: demo minh họa và dữ liệu thật.

## Demo thuần trong Visual Studio

Yêu cầu Node.js 24 trở lên. Trong Visual Studio chọn File > Open > Folder và mở thư mục có package.json này. Mở View > Terminal rồi chạy tại thư mục gốc:

```powershell
npm run setup
npm run demo
```

Lần đầu cài thư viện cần Internet. Sau đó demo chạy tại http://localhost:3000, không cần Antigravity, Docker, SQL Server, backend hoặc khóa AI. Có thể nháy đúp CHAY-DEMO.cmd để thực hiện các bước này. Đóng máy chủ web cũ đang dùng cổng 3000 trước khi chạy. Nhấn Ctrl+C để dừng.

Demo khởi tạo tài khoản học viên minh họa; đổi Học viên/Admin bằng thanh trạng thái. Có thể thử dashboard, test đầu vào, bài học, Writing/Speaking mô phỏng và quản trị mẫu. Dữ liệu demo lưu trong bộ nhớ, có thể mất khi tải lại trang hoặc khởi động lại; không dùng demo để kiểm tra lưu SQL thật. AI demo không đo phát âm hoặc cung cấp điểm thi chính thức.

Mở thư mục trong Visual Studio không chuyển ứng dụng thành dự án ASP.NET/.sln. Runtime của bản này là Node.js. Nếu cần IntelliSense/debug JavaScript đầy đủ, cài workload Node.js development trong Visual Studio Installer.

## Chạy với SQL Server thật

Đóng máy chủ demo. Chạy KET-NOI-SQLSERVER.cmd để kết nối Windows Authentication tới DESKTOP-FFS6P5A\SQLEXPRESS01, tạo bảng và seed nếu cần. Giữ cửa sổ backend mở. Chạy MO-WEB.cmd để mở frontend bình thường, chọn Live API rồi đăng ký tài khoản học viên.

Chi tiết: SQLSERVER.md. Log lần gần nhất của người dùng đã xác nhận TCP kết nối, schema đồng bộ và seed thành công. Lỗi quoting bước kiểm tra đã được sửa bằng tệp verify-database.js; vẫn cần xác nhận launcher đi hết tới PASS và kiểm thử frontend với DB thật. AI/Redis là dịch vụ riêng, không được script SQL Server khởi chạy.

## Cấu trúc

- client/: giao diện và demo adapter, kiểm thử frontend.
- backend-core/: API, auth/JWT, CAT, game hóa, Prisma và bộ kết nối SQL Server riêng.
- ai-service/: FastAPI/Whisper/LLM, mock có nhãn khi thiếu khóa LLM.
- docs/API-CONTRACT.md: hợp đồng dữ liệu frontend/backend.
- docker-compose.yml: tùy chọn PostgreSQL/Redis/AI/backend; xem HUONG-DAN-DOCKER.md.
- CHANGELOG.md: lịch sử sửa lỗi. Tệp điều phối Antigravity và bộ dựng kiểm tra cũ đã dọn khỏi bản mã nguồn.

## Kiểm thử

```powershell
npm run test:client
npm run test:backend
npm run build
```

Backend cần cài dependencies bằng npm ci trong backend-core nếu tải mã nguồn trên máy mới. Test SQL Server codec không thay thế kiểm thử truy vấn thật. Test AI: cài requirements.txt rồi chạy pytest trong ai-service bằng môi trường Python riêng.

Đã qua: các kiểm thử client/backend trong quá trình sửa lỗi, validate/generate SQL Server schema, production build và HTTP smoke checks. Kiểm thử live DB, cookie trình duyệt, Redis, audio/LLM thực và phát hành hoàn chỉnh vẫn còn cần nghiệm thu.

## Lưu và chuyển máy

ZIP bản sạch không chứa .git, node_modules, bộ dựng .next, môi trường Python, .env, khóa hoặc mật khẩu. Sau khi giải nén, mở thư mục trong Visual Studio và chạy npm run setup. Không đổi tên hoặc xóa package-lock.json; nó giúp cài đúng phiên bản thư viện đã kiểm tra.

Bản làm việc hiện tại vẫn giữ .git và .env.sqlserver trên máy. Không gửi các tệp .env hoặc đưa chúng lên GitHub. Database SQL Server không nằm trong ZIP mã nguồn; nếu cần chuyển cả dữ liệu hãy dùng chức năng Backup của SSMS riêng.

Hướng dẫn Visual Studio: https://learn.microsoft.com/en-us/visualstudio/ide/develop-code-in-visual-studio-without-projects-or-solutions
