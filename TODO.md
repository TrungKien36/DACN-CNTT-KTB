# Tiến độ DACN CNTT KTB

- [x] PREP-01: Trích xuất đặc tả dự án; xác nhận Git, Node và CLI đã cài.
- [x] PREP-02: Người dùng duyệt Gemini 3.8 Flash (High) thay 3.6 không khả dụng.
- [ ] CORE-01 [needs deeper review]: Đã viết API, schema Prisma, Redis cache, JWT/RBAC; 8 kiểm thử qua. Chờ kiểm thử PostgreSQL/Redis thực và các transaction cạnh tranh trước khi đóng.
- [ ] AI-01 [needs deeper review]: Đã viết FastAPI, Whisper, đánh giá JSON và mock có nhãn; 4 kiểm thử qua. Chờ xác minh provider live/audio, không bịa điểm phát âm từ transcript.
- [ ] UI-01 [blocked after 2 refactor loops]: TypeScript và 5 kiểm thử chức năng qua; 2 kiểm thử lỗi bổ sung thất bại: token có thể được ghi lại sau logout và mock review thưởng tim khi chưa làm lượt ôn mới. Không chạy vòng Antigravity thứ ba; chờ quyết định chuyển Codex trực tiếp sửa. Xem .agent-sync/artifacts/UI-01/CODEX-REVIEW.md.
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
| UI-01 | Antigravity | Gemini 3.8 Flash (High), user approved | sequential | client/, .agent-sync/artifacts/UI-01/, UI skill | API contract ready | blocked: CLI credentials unavailable to Codex; launcher prepared |
