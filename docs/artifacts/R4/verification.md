# R4 — nghiệm thu cục bộ 07/11/2026

- Antigravity conversation `1f39291f-f4d4-40c6-a2d2-4931e3d6e9d4`, Gemini 3.8 Flash (High), một vòng yêu cầu sửa. Codex rà soát và sửa tiếp token form, MIME test, dọn tệp, số liệu demo Python.
- `dotnet build EnglishFun.Web -c Release --no-restore`: 0 cảnh báo, 0 lỗi.
- `dotnet test EnglishFun.Tests -c Release --no-restore`: 84/84 đạt. Kiểm thử bao gồm CSRF, chủ sở hữu, quota đồng thời, nonce gửi trùng, worker retry/timeout, snapshot, nội dung rỗng/lỗi và dọn dữ liệu.
- `py -3.12 -m pytest services/EnglishFun.Ai/test_ai.py -q` với thư viện thử riêng: 6/6 đạt; một cảnh báo deprecation từ thư viện bên thứ ba.
- EF migration `AddR4CoachQueueAndQuotas` chỉ tạo `CoachJobs`, `CoachQuotaSlots` và chỉ mục. `through-r4.sql` sinh ở chế độ idempotent; EF báo không còn model change. **Không áp dụng lên SQL Server cá nhân.**
- Browser tích hợp cục bộ mở `http://127.0.0.1:5080` trên bản sao SQLite `preview-r4`, giữ 1 bài/30 XP/A1 cũ. Học viên gửi bài Writing, quan sát Pending → Succeeded, quota 1/5, tải lại dùng snapshot, lịch sử có mục mới. Kết quả ghi “Minh họa theo quy tắc”, không cấp điểm hoặc CEFR. Trang kết quả và lịch sử ở 360px có `scrollWidth=345 < innerWidth=360`; ảnh tại gói bằng chứng chat `R4-coach-history-360.png`.
- Chưa gọi AI thật, microphone thật, SQL Server cá nhân hoặc SMTP. Việc chạy công khai cần cấu hình và thử riêng.
