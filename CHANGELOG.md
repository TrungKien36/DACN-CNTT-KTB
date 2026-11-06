# Tiến độ triển khai

## UI-01 retry

- Người dùng đã chạy launcher. Headless print bị Antigravity từ chối command permission nhưng vẫn trả exit code 0; client/ vẫn trống. Không coi là hoàn tất.
- Đổi launcher sang --continue --prompt-interactive, giữ model gemini-3.8-flash-high và accept-edits. Quyền lệnh được hỏi trực tiếp, không tự động bỏ qua toàn bộ quyền.

## 2026-11-06

- Người dùng cho phép Gemini 3.8 Flash (High) thay cho 3.6 không khả dụng. Không sửa skill toàn cục.
- Chuẩn bị hợp đồng API, UI skill, task UI-01 và Git baseline nhánh TrungKien.
- Viết backend Express/Prisma/PostgreSQL, cache Redis và AI FastAPI. Có 8 kiểm thử backend và 4 kiểm thử AI qua; Prisma validate/generate qua.
- Review ban đầu: đã bổ sung giới hạn byte mật khẩu bcrypt, chống replay placement, idempotency answer/completion, refresh rotation, CSRF origin và ôn tập hồi tim có cooldown.
- Chưa closeout CORE-01/AI-01: chưa có DB/Redis integration, concurrent transaction tests hoặc AI live evidence. UI-01 chưa chạy; không có conversation ID để báo cáo.
- Quyền D: chưa được cấp; chuẩn bị trong outputs. Không push/deploy. Launcher dành cho người dùng chạy Antigravity bằng đăng nhập Windows; giữ kiểm soát quyền thay vì tự động bỏ qua mọi yêu cầu.
