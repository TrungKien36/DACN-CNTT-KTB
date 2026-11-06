# Tiến độ DACN CNTT KTB

- [x] PREP-01: Trích xuất đặc tả dự án; xác nhận Git, Node và CLI đã cài.
- [x] PREP-02: Người dùng duyệt Gemini 3.8 Flash (High) thay 3.6 không khả dụng.
- [ ] CORE-01: Backend API, PostgreSQL/Prisma, Redis, JWT/RBAC và kiểm thử nghiệp vụ.
- [ ] AI-01: FastAPI; Whisper và đánh giá văn bản; mock có nhãn khi thiếu khóa.
- [ ] UI-01: Antigravity triển khai client theo hợp đồng API; phụ thuộc hợp đồng API.
- [ ] QA-01: Build và kiểm thử tích hợp, kiểm tra trình duyệt, responsive và phân quyền.
- [ ] GIT-01: Commit nhánh TrungKien và chuẩn bị thao tác xác thực/push do người dùng kích hoạt.

## Trở ngại hiện tại

CLI đã đăng nhập trong phiên Windows của người dùng. Phiên công cụ Codex không đọc được Windows Credential Manager; không sao chép hoặc xuất token. Chưa chạy tác vụ Antigravity.
Quyền ghi D:\DACN-CNTT-KTB chưa được cấp; thư mục hiện tại là vùng chuẩn bị tạm.

## Quy tắc nghiệm thu

Antigravity chỉ cung cấp mã và bằng chứng, không tự đánh dấu hoàn tất. Codex kiểm tra diff, build, các nhánh lỗi auth/CAT/gamification/AI và kết quả UI trước khi đóng tác vụ. Không push, không công bố website, không ghi ngoài thư mục dự án.
