# R5 — nghiệm thu và bàn giao cục bộ 07/11/2026

## Mã và tài liệu

- Đã rà soát tích hợp R1–R4, giữ tiến độ SQLite qua bản xem thử R1→R5. R2-FIX1 sửa Review khi chưa lưu từ; Dashboard cũng phân biệt 0 từ với không có thẻ đến hạn.
- README, SQLSERVER, AI, KIEN-TRUC (thực thể, bảng ánh xạ chức năng và sơ đồ class/activity/sequence), KIEM-THU được cập nhật theo mã thực tế. Công cụ SQL kiểm tra kết nối chỉ chẩn đoán, không tự viết cấu hình hay áp migration. Chuỗi kết nối cá nhân được bỏ khỏi appsettings nguồn.
- Gói ZIP dùng danh sách file nguồn được chọn và lọc tệp tạm; không đóng SQLite, mail preview, key, bí mật, bin/obj, cache hay `.git`.
- `EnglishFun-MVC-R5-source.zip`: 202 file nguồn. SHA-256 và dung lượng được ghi trong manifest nằm ngoài ZIP. Đã giải nén bản nguồn, restore/build solution 0 cảnh báo/0 lỗi và chạy lại 84/84 bài kiểm thử từ ZIP; lần cập nhật cuối chỉ sửa trạng thái và tài liệu nghiệm thu.

## Kết quả kiểm chứng

| Kiểm tra | Kết quả |
| --- | --- |
| `dotnet build EnglishFun.sln -c Release --no-restore` | Đạt, 0 cảnh báo, 0 lỗi |
| `dotnet test EnglishFun.Tests/EnglishFun.Tests.csproj -c Release --no-restore` | 84/84 đạt, 0 bỏ qua |
| `py -3.12 -m pytest services/EnglishFun.Ai/test_ai.py -q` | 6/6 đạt, một cảnh báo deprecation từ thư viện thử |
| EF `migrations has-pending-model-changes` | Không còn thay đổi model chưa có migration |
| Parser PowerShell công cụ SQL | 0 lỗi cú pháp |
| Browser IAB cục bộ trên `http://127.0.0.1:5080` | Review 0 từ (Admin), 1 từ/chưa đến hạn (Student), Dashboard 0 từ, R4 Coach có job đã lưu; bản sao SQLite giữ 1 bài/30 XP/A1 |
| Review ở 360px | `scrollWidth=345`, `innerWidth=360`; không tràn ngang |

Ảnh browser trong outputs của chat: `R5-review-empty-360.png`, `R4-coach-history-360.png` và bằng chứng R1–R3. Các luồng bài học, CAT12, ngữ pháp, luyện đề, quyền Student/Admin, tài khoản và lịch sử đã được kiểm tra ở giai đoạn tương ứng; bộ test Release kiểm tra lại sau tích hợp.

## Giới hạn

Bản này chạy và được kiểm chứng **trên máy cục bộ**. Chưa kết nối hay áp migration lên SQL Server cá nhân; chưa thử SMTP, AI nhà cung cấp, microphone thật, tải lớn, tên miền hoặc vận hành công khai. Người dùng cần cấu hình các dịch vụ này và thử trong môi trường triển khai riêng trước khi công bố.
