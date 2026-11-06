# Tiến độ DACN CNTT KTB

- [ ] SQL-01 [integration pending]: Đã chuẩn bị SQL Server schema/client Windows Authentication, JSON codec và launcher cho DESKTOP-FFS6P5A\SQLEXPRESS01; 12 kiểm thử backend qua. Chờ PASS từ kết nối SQL thật để nghiệm thu DB.

- [x] PREP-01: Trích xuất đặc tả dự án; xác nhận Git, Node và CLI đã cài.
- [x] PREP-02: Người dùng duyệt Gemini 3.8 Flash (High) thay 3.6 không khả dụng.
- [ ] CORE-01 [needs deeper review]: Đã viết API, schema Prisma, Redis cache, JWT/RBAC; 8 kiểm thử qua. Chờ kiểm thử PostgreSQL/Redis thực và các transaction cạnh tranh trước khi đóng.
- [ ] AI-01 [needs deeper review]: Đã viết FastAPI, Whisper, đánh giá JSON và mock có nhãn; 4 kiểm thử qua. Chờ xác minh provider live/audio, không bịa điểm phát âm từ transcript.
- [ ] UI-01 [awaiting integration QA]: Hai lỗi chặn đã được Codex sửa trong UI-01-FIX1 theo yêu cầu người dùng. Giao diện/TypeScript/build và 11 kiểm thử qua; vẫn cần kiểm tra trình duyệt với backend/DB thực trước khi nghiệm thu toàn dự án.
- [x] UI-01-FIX1 [Codex]: Chặn phản hồi đăng nhập cũ sau logout/đổi danh tính; demo chỉ hồi tim khi hoàn thành lượt ôn mới. 11 kiểm thử và production build qua; xem .agent-sync/artifacts/UI-01/CODEX-FIX1.md.
- [ ] QA-01: Build và kiểm thử tích hợp, kiểm tra trình duyệt, responsive và phân quyền.
- [ ] GIT-01: Commit nhánh TrungKien và chuẩn bị thao tác xác thực/push do người dùng kích hoạt.

## Trở ngại hiện tại

CLI đã đăng nhập trong phiên Windows của người dùng. Phiên công cụ Codex không đọc được Windows Credential Manager; không sao chép hoặc xuất token. Chưa chạy tác vụ Antigravity.
Quyền ghi D:\DACN-CNTT-KTB chưa được cấp; thư mục hiện tại là vùng chuẩn bị tạm.

## Quy tắc nghiệm thu

Antigravity chỉ cung cấp mã và bằng chứng, không tự đánh dấu hoàn tất. Codex kiểm tra diff, build, các nhánh lỗi auth/CAT/gamification/AI và kết quả UI trước khi đóng tác vụ. Không push, không công bố website, không ghi ngoài thư mục dự án.

## Manifest Antigravity

| Task | Executor | Model | Mode | Write Scope | Depends On | Status |
| --- | --- | --- | --- | --- | --- | --- |
| UI-01 | Antigravity, followed by Codex FIX1 | Gemini 3.8 Flash (High), user approved | sequential | client/, .agent-sync/artifacts/UI-01/, UI skill | API contract ready | implementation reviewed; live integration QA pending |
