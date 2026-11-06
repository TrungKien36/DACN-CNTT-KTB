# Nghiệm thu bản MVC

## Kiểm thử tự động

Chạy KIEM-THU.cmd hoặc `dotnet test EnglishFun.sln`.

Bộ kiểm thử xác nhận: 12 câu CAT duy nhất, giới hạn cấp độ, kiểm tra đáp án ghép từ, hồi tim/chuỗi học, chống gửi lặp để lấy XP, lượt ôn mới/cooldown, bài bị khóa, kiểm tra chủ sở hữu, chuyển hướng đăng nhập, CSRF, chặn học viên vào admin, không nhận role Admin khi đăng ký, đăng xuất, trang quản trị và kiểm tra dữ liệu câu hỏi.

Mỗi lượt HTTP test có database SQLite riêng. Không dùng SQL Server hoặc tài khoản thật.

## Thử bằng trình duyệt

1. Chạy profile Demo, mở localhost:5080. Kiểm tra landing trên desktop và màn hình 360 px.
2. Chọn Học viên. Trong khóa cơ bản chỉ bài đầu mở; bài sau khóa. Khóa cao hơn cấp độ hiện tại cũng khóa.
3. Bắt đầu bài: thử trả lời sai, thử đầy đủ 5 dạng, hoàn thành. Chỉ cộng 30 XP lần đầu.
4. Khi thiếu tim, mở ôn một bài đã hoàn thành; hoàn tất lượt mới để nhận 1 tim. Không nhận lại bằng tải lại kết quả; tối đa một phần thưởng ôn trong 30 phút.
5. Làm hết 12 câu kiểm tra đầu vào, xem kết quả và cấp độ mới. Không thể gửi lại đáp án cũ để thay đổi kết quả.
6. Mở Writing, nhập “I is learning English every day.” rồi gửi. Kết quả phải có nhãn minh họa khi chưa cấu hình AI.
7. Speaking: nhập văn bản, xác nhận phát âm/độ trôi chảy không có điểm đo. Thử ghi/dừng/đặt lại; chưa có AI thì việc gửi âm thanh phải báo chưa cấu hình, không tạo transcript giả.
8. Vào Admin bằng học viên: nhận từ chối. Chọn Quản trị demo để thử thêm/sửa khóa, bài và câu hỏi.
9. Đăng xuất, truy cập lại Dashboard: yêu cầu đăng nhập.
10. Đóng rồi chạy lại: dữ liệu Demo còn. Chuyển sang SQL Server và xác nhận database **DACN_CNTT_KTB_MVC** riêng trong SSMS.

Microphone, phát âm của trình duyệt và AI live phụ thuộc thiết bị/dịch vụ thật. Không coi build thành công là bằng chứng đã thử các khả năng này.

## Bằng chứng xác nhận

- Build và kiểm thử tự động được chạy trên .NET 10.
- Các trang chính được kiểm tra HTTP với cookie và antiforgery thực.
- Migration được tạo cho SQL Server; việc truy cập instance Windows của người dùng cần xác nhận bằng launcher trên máy.
