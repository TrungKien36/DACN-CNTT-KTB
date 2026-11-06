# Tiêu chí nghiệm thu bản tự học EnglishFun

## Phạm vi phiên bản

Sản phẩm tự học tiếng Anh cho người Việt, chạy từ Visual Studio và có cấu hình đưa lên máy chủ. Nội dung tham khảo là cách tổ chức website nhaitopik.com, không phải dữ liệu để sao chép. Không mở thanh toán hoặc tuyên bố có chứng chỉ/giáo trình được kiểm định.

## Luồng người học bắt buộc

| Luồng | Kết quả cần quan sát | Trường hợp lỗi cần kiểm tra |
| --- | --- | --- |
| Tài khoản | Đăng ký, đăng nhập, đăng xuất, sửa tên và đổi mật khẩu | Email trùng, role giả, CSRF, phiên cũ sau đổi mật khẩu |
| Khôi phục mật khẩu | Link có hạn dùng, dùng một lần, không lộ email tồn tại | Token sửa/đã dùng/hết hạn, SMTP chưa cấu hình |
| Lộ trình | Trình độ và tiến độ thật, bài được mở đúng điều kiện | Bài khóa, khóa chưa có bài, nội dung bị gỡ |
| Bài học | 5 dạng tương tác, phản hồi, hoàn thành và XP | Gửi lặp, người khác sở hữu lượt, hết tim |
| Từ vựng | Tìm theo từ/chủ đề/cấp độ, lưu vào sổ từ | Nội dung trống, ID không có, lưu trùng |
| Ôn tập | Thẻ đến hạn, lật đáp án, tự đánh giá và ngày ôn sau | Gửi lặp, gửi trước khi đến hạn, dùng thẻ người khác |
| Ngữ pháp | Chủ điểm, giải thích/ví dụ và bài thực hành | Câu/đáp án không hợp lệ, thao tác không có quyền |
| Luyện đề | Bắt đầu, lưu đáp án, hết giờ/nộp bài, điểm và lịch sử | Sửa đáp án sau nộp, đồng hồ máy bị sửa, ID lượt người khác |
| Coach | Gửi bài một lần, xem trạng thái chờ/đang xử lý/kết quả, lịch sử | Quá hạn mức, dịch vụ lỗi, timeout, dữ liệu phản hồi không hợp lệ |
| Quản trị | Quản lý nội dung tương ứng module, quyền server | Student gọi POST trực tiếp, xóa nội dung có lịch sử |

## Nguyên tắc dữ liệu

- Học, thi, ôn tập và Coach đều gắn chủ sở hữu và lưu trạng thái ở máy chủ.
- Đề đang làm không gửi đáp án đúng hoặc lời giải xuống HTML/JSON. Chỉ cho xem khi đã kết thúc.
- Không cộng XP, thay đổi lịch ôn hoặc nhận thưởng hai lần khi tải lại/gửi lại.
- Câu hỏi tự biên soạn được ghi đúng nguồn; không gọi đề mẫu là đề TOEIC/IELTS chính thức.
- Điểm đầu vào và Coach là ước lượng học tập, không chứng nhận. Không suy diễn phát âm từ transcript.
- Kiểm thử dùng SQLite riêng, không truy cập cấu hình SQL Server hay AI cá nhân.
- Thay đổi schema chỉ chạy trên database thử; script/migration triển khai phải được thực hiện tường minh sau sao lưu.

## Giao diện và cấu trúc

Mỗi chức năng có Controller, ViewModel, Service và Views rõ ràng; mỗi entity có file riêng. Không đưa logic chấm điểm/lưu điểm vào View hoặc JavaScript. Cấu hình và thao tác SQL ở Data/ và công cụ ở tools/, không rải file chạy nhanh ở root.

Giao diện có trạng thái trống/lỗi/chờ, nhãn và focus cho bàn phím, menu mobile hoạt động, không có số liệu quảng cáo giả và liên kết chết. Kiểm tra 360px và desktop; bảng quản trị có vùng cuộn riêng khi cần.

## Các phụ thuộc trước khi ra mắt công khai

Chọn hosting/domain, SQL triển khai/chứng chỉ/sao lưu, cấu hình SMTP, nhà cung cấp/model AI đang hỗ trợ, hạn mức/ngân sách và chính sách lưu nội dung. Chưa có thông tin này thì có thể nghiệm thu bản chạy cục bộ, không ghi đã triển khai công khai hoặc đủ tải 1 triệu người.

## Bằng chứng cần lưu

Báo cáo từng task: file thay đổi, kiểm thử pass/fail và số lượng, lệnh build, ảnh trình duyệt khi có quyền, lỗi còn lại. Codex chỉ đóng task sau khi kiểm tra diff và tự xác nhận kiểm thử. Source ZIP không chứa database, key, email preview, bin/obj hoặc cấu hình riêng.

