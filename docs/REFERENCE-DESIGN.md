# Định hướng giao diện và tổ chức MVC

## Yêu cầu người dùng

Phát triển web thành sản phẩm dùng được; bố trí MVC dễ quan sát và kiểm tra. Tham khảo https://nhaitopik.com/. Giữ lĩnh vực học tiếng Anh của dự án hiện tại.

## Quan sát trang tham khảo (06/11/2026)

Trang chủ có điều hướng bên trái, khu nội dung chính rộng, các thẻ khóa theo cấp độ và nhóm chức năng học/ôn/luyện đề. Trang lộ trình thể hiện chặng học và tiến độ; trang luyện đề hiển thị số câu, thời lượng và lịch sử. Các trang đã đọc: [Trang chủ](https://nhaitopik.com/), [Lộ trình](https://nhaitopik.com/lo-trinh), [Luyện đề](https://nhaitopik.com/topik).

Đây là tham khảo cách sắp xếp thông tin; không sao chép tên, logo, hình ảnh, tài liệu hoặc nội dung đề của website đó.

## Áp dụng cho EnglishFun

- Điều hướng cố định trên desktop; menu thu gọn được trên mobile bằng nút có nhãn và trạng thái aria-expanded.
- Nhóm Học tập: Tổng quan, Lộ trình, Từ vựng, Ngữ pháp, Ôn tập, Luyện đề.
- Nhóm Cá nhân: AI Coach, Thành tích, Hồ sơ; Quản trị chỉ hiện đúng role.
- Trang chủ giới thiệu rõ học tiếng Anh cho người Việt; thẻ cấp độ và chủ đề riêng, nút bắt đầu/tiếp tục học rõ.
- Dashboard ưu tiên việc tiếp theo và tiến độ thật; không dùng thống kê quảng cáo giả, số người dùng giả hoặc link chết.
- Màu nhấn xanh lam, bố cục có khoảng thở, thẻ nội dung có phân cấp; thành tích dùng màu có chủ đích và luôn có chữ, không chỉ màu.
- Có trạng thái trống/lỗi/đang gửi. Không lộ tên class, lỗi kỹ thuật hoặc gợi ý API key trong luồng học; cấu hình dành cho tài liệu/quản trị.
- Tương tác bàn phím rõ, focus-visible, reduced motion, chữ dễ đọc. Không tràn ngang ở 360px trừ bảng quản trị có vùng cuộn riêng.
- Không thêm mục chưa có trang hoạt động; mở menu mới cùng lúc với module tương ứng ở task sau.

## Cấu trúc mục tiêu

EnglishFun.sln ở gốc, hai project EnglishFun.Web và EnglishFun.Tests hiển thị trực tiếp. Trong Web: Controllers, Models/Entities, Models/ViewModels theo tính năng, Views theo controller, Services theo tính năng, Data/Migrations, wwwroot/css và wwwroot/js. Mỗi entity/class chính có file riêng, Razor nhiều dòng dễ đọc.

Công cụ CMD/PowerShell/SQL phụ trợ để trong tools/ hoặc Data/Scripts, không rải ở thư mục chính; cách chạy chính là chọn profile trong Visual Studio. Dịch vụ Python nằm riêng ở services/EnglishFun.Ai. Giữ đường dẫn tương đối và cập nhật solution/tài liệu/test, không đổi tên namespace chỉ vì di chuyển thư mục.

