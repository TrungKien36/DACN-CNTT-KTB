# Kết nối dữ liệu và kiểm tra trên Windows

1. Cài Docker Desktop theo https://docs.docker.com/desktop/setup/install/windows-install/ và mở ứng dụng. Chọn Linux containers / WSL 2 khi phù hợp với máy; hoàn tất các bước cài đặt mà Docker yêu cầu.
2. Nháy đúp KET-NOI-DU-LIEU.cmd trong thư mục dự án. Lần đầu script tạo .env với bí mật ngẫu nhiên, khởi chạy PostgreSQL/Redis/backend/AI, tạo schema và dữ liệu mẫu rồi gọi health API. .env hiện có được giữ nguyên. Không có mật khẩu admin mặc định, không reset volume, không dùng accept-data-loss và không thao tác Docker host từ xa.
3. Khi thấy PASS, đóng máy chủ frontend cũ nếu đang chạy, rồi mở MO-WEB.cmd. Tệp này build bản mới và giữ máy chủ hoạt động tại http://localhost:3000.
4. Chọn Live API, đăng ký tài khoản học viên (mật khẩu ít nhất 10 ký tự), đăng nhập và mở dashboard. Không chọn Demo khi kiểm tra lưu dữ liệu thật.
5. Làm đủ 12 câu kiểm tra đầu vào; kiểm tra có kết quả CEFR và lộ trình. Làm một bài học đến khi trả lời đúng hết, ghi lại XP/tim. Tải lại trang rồi đăng xuất/đăng nhập: tiến độ và XP phải giữ nguyên. Hoàn thành lại cùng bài không được cộng XP thêm. Đăng xuất phải xóa danh tính hiển thị, không tự đăng nhập lại trong cùng phiên.
6. Dùng tài khoản học viên mở /admin: phải bị từ chối. Có thể thử Writing: khi chưa cấu hình LLM key, kết quả phải ghi rõ mock/demo. Ghi âm chuyển văn bản bằng Whisper cần OPENAI_API_KEY; chưa có khóa phải hiện lỗi rõ ràng, không tự tạo transcript.

## Thông tin kết nối PostgreSQL

- Host: localhost; port: 5432; database: ktb; user: ktb.
- Mật khẩu được script tạo trong .env tại gốc dự án. Không gửi tệp này hoặc chụp giá trị mật khẩu lên chat. Trong Docker, backend tự dùng host postgres thay cho localhost.
- Redis dùng localhost:6379 cho công cụ chạy ngoài Docker, host redis:6379 cho backend trong Docker.
- Kiểm tra nhanh: mở http://localhost:4000/api/health. Phản hồi mong đợi {"status":"ok"}; endpoint có truy vấn DB thật nên không chỉ xác nhận máy chủ HTTP.
- Có thể dùng pgAdmin hoặc công cụ quản lý PostgreSQL để xem User, Course, Lesson, UserProgress và PlacementTestResult. Không sửa trực tiếp mật khẩu/hash hoặc dữ liệu phiên.

## Phạm vi đã kiểm tra

Script đã kiểm tra cú pháp PowerShell. Chưa chạy Docker end-to-end vì Docker Desktop chưa được cài trên máy tại thời điểm chuẩn bị. Nếu gặp lỗi, giữ nguyên cửa sổ và cung cấp thông báo lỗi, tránh gửi .env hoặc khóa API. Lần đầu cần tải container và cài dependencies nên thời gian tùy kết nối mạng.
