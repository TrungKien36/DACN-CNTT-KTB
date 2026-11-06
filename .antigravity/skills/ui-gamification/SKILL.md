---
name: ui-gamification
description: Quy chuẩn thiết kế giao diện Game hóa EdTech tối giản cho DACN CNTT KTB.
---

# Quy Chuẩn Giao Diện Game Hóa EdTech (DACN-CNTT-KTB)

## 1. Triết Lý Thiết Kế: Minimalist EdTech Gamification
- Kết hợp sự tinh tế, lịch sự của Notion/Linear với nhịp điệu tương tác phản xạ thông minh của Duolingo.
- Tuyệt đối không lạm dụng hoạt hình lòe loẹt, chuyển màu gradient rối mắt hoặc đổ bóng dày.
- Khoảng trắng (whitespace) rộng rãi, bố cục thoáng đãng, tập trung tối đa vào văn bản học thuật (TOEIC, IELTS).

## 2. Bảng Màu Quy Chuẩn
- **Nền chính (Background)**: Trắng tinh khiết `#FFFFFF` và Xám tuyết nhạt `#F8FAFC`.
- **Văn bản chính (Foreground)**: Đen than chì `#0F172A` cho tiêu đề, Xám đá `#475569` cho nội dung phụ.
- **Đường viền (Border)**: Xám viền mảnh `#E2E8F0`.
- **Điểm nhấn ngữ nghĩa (Semantic Accents)**:
  - *Chính xác / Hoàn thành (Success)*: Xanh lục bảo dịu `#10B981`.
  - *Chuỗi ngày học & XP (Streak / Amber)*: Cam hổ phách `#F59E0B`.
  - *Tim năng lượng & Báo lỗi (Heart / Coral)*: Đỏ san hô `#F43F5E`.
  - *Nút hành động & AI Coach (Primary)*: Xanh lam cổ điển `#2563EB`.

## 3. Quy Cách Component & Typography
- **Bo góc (Border Radius)**: Bo chuẩn 12px (`rounded-xl` / `rounded-lg`).
- **Typography**: Inter kết hợp font hệ thống dự phòng (`-apple-system, BlinkMacSystemFont, Segoe UI`).
- **Hiệu ứng chuyển động (Micro-interactions)**:
  - Sử dụng Framer Motion cho các chuyển động vi mô (tiến trình, phản hồi câu hỏi, modal).
  - Tôn trọng thuộc tính `prefers-reduced-motion` đối với người dùng nhạy cảm.

## 4. Tương Tác & Gamification Flow
- **Thanh trạng thái Game hóa (UserStatsBar)**:
  - Ngọn lửa Streak (🔥): Đếm ngày liên tục, cập nhật khi hoàn thành bài học.
  - Tim năng lượng (❤️): 5 tim tối đa. Trả lời sai trừ 1 tim; khi về 0 chặn làm bài mới (`409 HEARTS_EMPTY`) và điều hướng tới bài ôn tập để hồi tim.
  - Điểm kinh nghiệm (⚡ XP): Cộng điểm ngay sau khi làm đúng và thưởng lớn khi kết thúc bài học.
- **Bài kiểm tra thích ứng (Adaptive Placement Test - CAT)**:
  - Khởi đầu ở Level 3 (B1).
  - Làm đúng tăng 1 cấp, làm sai giảm 1 cấp (giới hạn từ Level 1 đến 6).
  - Trải qua đúng 12 câu, tính toán trình độ CEFR tương ứng và quy đổi sang dải điểm TOEIC / IELTS.
- **Phòng Luyện AI Speaking & Writing Coach**:
  - AI Speaking tích hợp Waveform Visualizer thời gian thực qua Web Audio API; dọn dẹp (cleanup) toàn bộ MediaStreamTrack sau khi dừng thu.
  - Chế độ văn bản thuần túy (Text-only) trả về điểm phát âm `null` theo đúng hợp đồng, không tự giả mạo điểm.

## 5. Quy Chuẩn API Adapter & Demo Mode
- **Phân tách Adapter**:
  - Live API Mode kết nối trực tiếp đến backend qua Axios (`http://localhost:4000/api`). Khi lỗi kết nối, hiển thị thông báo lỗi thật kèm nút Thử lại, không âm thầm chuyển sang mock.
  - Mock Mode (Demo) chỉ kích hoạt khi người dùng chủ động chọn, luôn gắn huy hiệu "DỮ LIỆU DEMO".
- **Bảo mật Quản trị (Admin RBAC)**:
  - Tuyệt đối không dùng `localStorage` để phân quyền admin.
  - Không phát lệnh gọi API Admin khi người dùng chưa có vai trò `admin`; bảo mật thật luôn được thực thi tại server.
