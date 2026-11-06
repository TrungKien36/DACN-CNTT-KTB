# DACN CNTT KTB

**SQL Server local:** hỗ trợ instance Windows `DESKTOP-FFS6P5A\SQLEXPRESS01`. Mở `KET-NOI-SQLSERVER.cmd`, xem hướng dẫn `SQLSERVER.md`. Không cần Docker cho database; giữ nguyên cấu hình PostgreSQL nếu cần dùng lại. Kết nối thực tế vẫn cần được xác nhận bằng PASS trên máy người dùng.

Hệ thống học tiếng Anh tích hợp game hóa theo tài liệu người dùng. Đã triển khai backend và dịch vụ AI ban đầu; giao diện đang chờ Antigravity. Chưa nghiệm thu ứng dụng hoàn chỉnh.

## Trạng thái

Đã có frontend Next.js với chế độ demo chủ động và live adapter. Sau hai vòng Antigravity, Codex đã trực tiếp sửa hai lỗi session/ôn tập (UI-01-FIX1): 11 kiểm thử client và production build qua. Backend Express/Prisma/PostgreSQL gồm auth JWT + refresh rotation, RBAC, CAT, lessons/progress, hearts/streak/XP, Redis cache ranking, coach proxy và admin API. AI FastAPI có đánh giá JSON, Whisper, demo gắn nhãn khi chưa có khóa LLM. Toàn dự án vẫn chờ kiểm thử tích hợp DB/Redis/AI thực; chưa tuyên bố production-ready.

Kiểm thử frontend bằng `cd client` và `npm test` với Node 24 trở lên. Bản dựng kiểm tra độc lập dùng `NEXT_BUILD_DIR=.next-check` để không ghi đè preview cũ. Đã kiểm tra HTTP bằng máy chủ tạm trong phiên kiểm chứng; chưa xác nhận truy cập preview từ phiên Windows của người dùng. Khi chạy lại bình thường có thể dùng `npm run build` và `npm start` trong client.

Model người dùng phê duyệt: Gemini 3.8 Flash (High), thay cho Gemini 3.6 Flash (High) không còn trong danh sách khả dụng.

Tạm chuẩn bị tại thư mục outputs của cuộc trò chuyện vì chưa được cấp quyền ghi D:\DACN-CNTT-KTB. Không tự động đẩy GitHub. Mọi quy đổi CEFR/TOEIC/IELTS là ước lượng giáo dục, không phải chứng chỉ chính thức.

## Khởi chạy frontend bằng phiên Antigravity đã đăng nhập

Nháy đúp BAT-DAU.cmd. Tệp này chạy START-FRONTEND.ps1 trong thư mục dự án với model gemini-3.8-flash-high và prompt UI-01. Giữ cửa sổ mở; xem các yêu cầu quyền nếu xuất hiện. Chỉ tự động chấp nhận chỉnh sửa, không bật chế độ bỏ qua toàn bộ quyền. Không thực hiện push hoặc deploy. Khi agent dừng, Codex phải review mã, build và bằng chứng trước khi nghiệm thu.

Launcher hiện tiếp tục đúng conversation UI-01 `72d8554a-a7c8-4e05-b75c-c95432edae49` ở chế độ tương tác. Lượt print trước bị chặn command permission và không tạo frontend; exit code 0 không phải bằng chứng hoàn tất.

## Chạy backend và AI khi có Docker Desktop

1. Sao chép .env.example thành .env ở gốc dự án. Đặt POSTGRES_PASSWORD bằng chuỗi ngẫu nhiên URL-safe, JWT_SECRET ít nhất 32 ký tự và AI_SERVICE_KEY ngẫu nhiên. Đây là bí mật cục bộ, không đưa vào Git.
2. Chạy `docker compose up -d --build`.
3. Khởi tạo schema và dữ liệu: `docker compose exec backend npm run db:push` rồi `docker compose exec backend npm run db:seed`.
4. Backend ở http://localhost:4000/api, AI ở http://localhost:8000/docs. AI yêu cầu x-service-key; gọi qua backend, không đưa service key vào frontend.
5. Tài khoản học viên được đăng ký qua API. Muốn seed admin, truyền ADMIN_EMAIL/ADMIN_PASSWORD (ít nhất 12 ký tự) khi chạy db:seed. Không có mật khẩu admin mặc định.

Môi trường hiện tại chưa có Docker trong PATH; chưa chạy PostgreSQL/Redis hoặc thử schema/seed trên DB thực. Không sử dụng db:push với DB production; bổ sung migration được review trước khi triển khai thật.

## Kiểm chứng đã thực hiện

- `npm test` trong backend-core: 8 kiểm thử qua, gồm CAT, tim/streak, chống lộ đáp án và HTTP từ chối anonymous/forged token/cross-origin.
- `prisma validate` và `prisma generate`: qua.
- `node --check src/server.js` và `node --check prisma/seed.js`: qua.
- `pytest ai-service/test_ai.py`: 4 kiểm thử qua; dùng dependencies cục bộ trong vùng làm việc.
- Chưa thử login/refresh/transaction cạnh tranh trên PostgreSQL, Redis cache thực, audio/LLM live, build frontend hoặc browser QA. Các phần này vẫn là điều kiện nghiệm thu.

## Giới hạn hiện tại

Ngân hàng placement có 72 record nhưng dùng lặp mẫu ngữ pháp theo cấp độ; cần mở rộng nội dung độc lập trước khi sử dụng để đánh giá thật. Khung quy đổi CEFR/IELTS/TOEIC chỉ phục vụ minh họa. Mock AI không thực hiện đo lường ngôn ngữ đáng tin cậy; phần pronunciation/fluency từ văn bản luôn null. Chưa có phân tích âm vị từ audio.
