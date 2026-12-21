# Kiểm thử và nghiệm thu EnglishFun

## Chạy tự động

Từ thư mục solution:

```powershell
dotnet restore EnglishFun.sln
dotnet build EnglishFun.sln -c Release
dotnet test EnglishFun.Tests/EnglishFun.Tests.csproj -c Release
```

Kiểm tra dịch vụ AI tùy chọn bằng Python 3.12 và môi trường đã cài `services/EnglishFun.Ai/requirements.txt`:

```powershell
cd services/EnglishFun.Ai
py -3.12 -m pytest test_ai.py -q
```

HTTP tests ép dùng SQLite tạm, chặn gọi AI ngoài, không kết nối SQL Server cá nhân. Bộ test bao gồm quyền và CSRF, đăng ký/phiên, bài học/CAT12, từ vựng/SRS/ngữ pháp, luyện đề và Coach queue/quota/nonce/retry/snapshot/retention. Kết quả đợt R5 ghi tại `docs/artifacts/R5/verification.md`; xem bằng chứng R1–R4 trong các thư mục tương ứng.

## Kịch bản trình duyệt

Dùng profile Demo trên SQLite riêng. Trên desktop và 360px, kiểm tra sidebar/menu, tràn ngang, nhãn và lỗi rỗng.

1. Vào học viên demo: Dashboard hiển thị cấp độ, XP và bài mở; học năm dạng câu, tải lại kiểm tra tiến độ; hoàn tất một lần nhận 30 XP và mở bài tiếp. Bài khóa không truy cập được.
2. Kiểm tra CAT12: nộp đủ 12 câu, đọc căn cứ ước lượng và giới hạn; xem lại lịch sử.
3. Từ vựng: lọc, lưu một từ, gửi lưu trùng; Review phân biệt sổ từ trống, có từ nhưng chưa đến hạn, và thẻ đến hạn. Lật thẻ, tự đánh giá, xem ngày ôn sau.
4. Ngữ pháp: mở chủ điểm, trả lời, xem kết quả và lịch sử. Luyện đề: bắt đầu, lưu đáp án, tải lại, nộp hoặc hết giờ, xem điểm/lời giải; không sửa sau nộp.
5. Coach: gửi Writing một lần, thấy Pending/Processing rồi Succeeded/Failed, quota và lịch sử. Demo chỉ hiện gợi ý quy tắc không có điểm/CEFR; audio thiếu dịch vụ thật phải báo lỗi, không giả transcript. Gửi trùng không dùng thêm quota.
6. Chuyển quản trị demo: xem các màn quản lý khóa/bài/câu hỏi, từ, ngữ pháp, bộ đề. Học viên thường bị từ chối khu Admin. Đăng xuất làm mất quyền; tài khoản mới chỉ được Student.
7. Khôi phục mật khẩu/SMTP và AI thật kiểm tra bằng bộ HTTP test cô lập hoặc môi trường thử có cấu hình. Không đổi mật khẩu qua tự động hóa trình duyệt. Không dùng dữ liệu hoặc dịch vụ cá nhân cho nghiệm thu.

## Dữ liệu và triển khai

Dùng `Database__DataDirectory` riêng cho mỗi bản xem thử. SQLite Development bổ sung bảng còn thiếu mà không xóa dữ liệu cũ; kiểm tra dữ liệu được giữ khi nâng R1→R4. SQL Server cần sao lưu và áp dụng `through-r4.sql` tường minh. Không coi build/test SQLite là bằng chứng SQL Server cá nhân, SMTP/AI thật, microphone thật hoặc tải lớn đã vận hành.

