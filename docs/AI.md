# AI Coach tùy chọn

Bản Demo C# chạy được hoàn toàn khi bỏ qua tài liệu này. Coach mặc định trả gợi ý theo quy tắc có nhãn minh họa. Không có transcript âm thanh giả.

Dịch vụ FastAPI được giữ trong ai-service. Khi cấu hình, web C# gửi nội dung người học đến dịch vụ này; dịch vụ tiếp tục gửi sang nhà cung cấp AI bạn chọn.

1. Dùng Python, tạo môi trường ảo riêng và cài ai-service/requirements.txt.
2. Tạo một khóa ngẫu nhiên riêng, đặt **AI_SERVICE_KEY** cho tiến trình Python.
3. Đặt cùng khóa đó vào User Secrets **Ai:ServiceKey** của project EnglishFun.Web. Đặt **Ai:BaseUrl** là **http://127.0.0.1:8000**.
4. Chạy `python -m uvicorn main:app --host 127.0.0.1 --port 8000` từ ai-service.
5. Để chấm bằng mô hình thật, đặt **LLM_API_KEY**, **LLM_MODEL** và khi cần **LLM_BASE_URL** cho Python. Không có LLM_API_KEY thì dịch vụ vẫn trả mode=mock.
6. Chuyển giọng nói dùng **OPENAI_API_KEY** cho dịch vụ OpenAI audio/transcriptions với whisper-1. Khi thiếu khóa này, âm thanh báo lỗi rõ. Khóa chấm bài LLM_API_KEY và khóa chuyển giọng nói được cấu hình riêng.

Ví dụ đặt cấu hình web (thay giá trị khóa bằng khóa riêng):

```powershell
dotnet user-secrets set "Ai:BaseUrl" "http://127.0.0.1:8000" --project mvc/EnglishFun.Web
dotnet user-secrets set "Ai:ServiceKey" "khoa-rieng-trung-voi-AI_SERVICE_KEY" --project mvc/EnglishFun.Web
```

User Secrets chỉ được tải trong môi trường Development, không đưa vào Git. Khi triển khai, dùng biến môi trường **Ai__BaseUrl**, **Ai__ServiceKey** và kho bí mật của máy chủ. Không đặt khóa vào Views hoặc wwwroot.

Mức điểm/CEFR là ước lượng học tập, không phải chứng nhận. Speaking bằng văn bản không đo phát âm. Lỗi dịch vụ thật hiển thị lỗi, không âm thầm đổi sang kết quả demo.
