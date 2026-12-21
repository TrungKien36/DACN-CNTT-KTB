# Xác minh độc lập bản sửa — 08/11/2026

Kết quả: xác nhận các thay đổi xử lý R4-FIX2–FIX6 có trong mã, các regression đạt; bản sửa reset/rate limit vẫn đạt bộ test. Không phát hiện lỗi mới trong phạm vi review tập trung này. Không phải chứng nhận an toàn hoặc kiểm thử đầy đủ cho vận hành công khai.

## Tự chạy lại

- `dotnet test EnglishFun.sln -c Release --no-restore -m:1 -nr:false --verbosity minimal`: 110/110 đạt, 0 bỏ qua; Web và Tests biên dịch thành công.
- `dotnet test docs/artifacts/AUDIT-2026-11-07/EnglishFun.Audit.csproj -c Release --no-restore -m:1 -nr:false --verbosity minimal`: 4/4 đạt.
- `node docs/artifacts/AUDIT-2026-11-07/audio-nonce-repro.cjs`: đạt.
- `node EnglishFun.Tests/js/audio-nonce.test.cjs`: đạt, hai lượt liên tiếp/failed job/uncertain retry/reset.
- `node EnglishFun.Tests/js/coach-polling.test.cjs`: đạt, mô phỏng job 60 giây/429/503/mất kết nối/terminal stop.
- Python AI: 6/6 đạt; 1 cảnh báo Starlette/httpx deprecation.

Đã rà đường truyền Kind của Coach, quyết định Demo dùng chung service/worker, ResponseHeadersRead và đọc stream tối đa 100 KB + 1 byte trước từ chối, loại bỏ điểm acoustic không có bằng chứng. Kiểm tra regression stream dùng CountingStream và cả writing/audio khi Content-Length thiếu, khai thiếu hoặc khai quá.

## ZIP

Đã kiểm tra archive `EnglishFun-MVC-AUDIT-FIXES-2026-11-08-source.zip` tại thư mục outputs của chat bàn giao:

- SHA-256 `8a82b64ed5075511efc14853132a4fef6be6750fd7124abf770c82f4ab92c8a9`, khớp manifest.
- 217 file; CRC không lỗi.
- Sau loại prefix `EnglishFun/`, toàn bộ 217 file trùng byte với nguồn đang được kiểm thử tại thời điểm đối chiếu.
- Không thấy đường dẫn bin/obj/.git/App_Data/__pycache__/.venv, appsettings.Local.json, .env, hoặc file .db/.key/.pem trong archive. Đây là kiểm tra cấu trúc/tên file, không phải cam kết đã quét mọi bí mật có thể có trong nội dung.
- Lượt này không giải nén/build lại ZIP vì file đã đối chiếu trùng nguồn. Việc giải nén/build trước đó là bằng chứng được báo cáo bởi chat bàn giao, không ghi thành việc tự thực hiện trong lượt này.

## Giới hạn

Không mở lại trình duyệt hoặc dùng microphone trong lượt xác minh này; ảnh/UI desktop360 là bằng chứng từ chat bàn giao. Không SQL cá nhân, SMTP thật, AI trả phí, tải lớn hay triển khai công khai. Các kiểm thử dùng môi trường cô lập/adapter giả lập. Không sửa runtime, không chạy Antigravity, không push/deploy và không thay đổi ZIP. Báo cáo xác minh này được thêm sau khi đối chiếu ZIP nên không nằm trong archive đã bàn giao.
