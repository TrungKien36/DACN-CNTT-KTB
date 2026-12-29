using System.Text.Json;
using EnglishFun.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace EnglishFun.Web.Data;

public static class LearningContentSeeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        await SeedVocabularyAsync(db);
        await SeedGrammarAsync(db);
    }

    private static async Task SeedVocabularyAsync(AppDbContext db)
    {
        var words = new List<VocabularyWord>
        {
            // 1. Daily Life (11 words)
            new()
            {
                Word = "breakfast",
                Topic = "Daily Life",
                PartOfSpeech = "noun",
                Ipa = "/ˈbrek.fəst/",
                VietnameseDefinition = "Bữa ăn sáng, bữa ăn đầu tiên trong ngày.",
                EnglishExample = "I always eat a healthy breakfast before going to class.",
                VietnameseTranslation = "Tôi luôn ăn một bữa sáng lành mạnh trước khi đến lớp.",
                Cefr = "A1"
            },
            new()
            {
                Word = "commute",
                Topic = "Daily Life",
                PartOfSpeech = "verb",
                Ipa = "/kəˈmjuːt/",
                VietnameseDefinition = "Đi lại đều đặn hàng ngày giữa nơi ở và nơi làm việc.",
                EnglishExample = "Many employees commute to the city center by train.",
                VietnameseTranslation = "Nhiều nhân viên đi lại vào trung tâm thành phố bằng tàu hỏa.",
                Cefr = "B1"
            },
            new()
            {
                Word = "routine",
                Topic = "Daily Life",
                PartOfSpeech = "noun",
                Ipa = "/ruːˈtiːn/",
                VietnameseDefinition = "Thói quen, lịch trình sinh hoạt hoặc làm việc hàng ngày.",
                EnglishExample = "A morning exercise routine keeps me energetic all day.",
                VietnameseTranslation = "Lịch trình tập thể dục buổi sáng giúp tôi tràn đầy năng lượng cả ngày.",
                Cefr = "A2"
            },
            new()
            {
                Word = "grocery",
                Topic = "Daily Life",
                PartOfSpeech = "noun",
                Ipa = "/ˈɡroʊ.sɚ.i/",
                VietnameseDefinition = "Thực phẩm và đồ dùng thiết yếu hàng ngày; cửa hàng tạp hóa.",
                EnglishExample = "We go to the local grocery store every Saturday morning.",
                VietnameseTranslation = "Chúng tôi đi đến cửa hàng tạp hóa địa phương vào mỗi sáng thứ Bảy.",
                Cefr = "A1"
            },
            new()
            {
                Word = "neighborhood",
                Topic = "Daily Life",
                PartOfSpeech = "noun",
                Ipa = "/ˈneɪ.bɚ.hʊd/",
                VietnameseDefinition = "Khu vực dân cư lân cận xung quanh nơi ở.",
                EnglishExample = "The neighborhood is very quiet and friendly.",
                VietnameseTranslation = "Khu phố này rất yên tĩnh và thân thiện.",
                Cefr = "A2"
            },
            new()
            {
                Word = "relax",
                Topic = "Daily Life",
                PartOfSpeech = "verb",
                Ipa = "/rɪˈlæks/",
                VietnameseDefinition = "Thư giãn, nghỉ ngơi sau thời gian học tập hoặc làm việc.",
                EnglishExample = "Listening to soft music helps me relax after a busy workday.",
                VietnameseTranslation = "Nghe nhạc nhẹ giúp tôi thư giãn sau một ngày làm việc bận rộn.",
                Cefr = "A1"
            },
            new()
            {
                Word = "chore",
                Topic = "Daily Life",
                PartOfSpeech = "noun",
                Ipa = "/tʃɔːr/",
                VietnameseDefinition = "Công việc vặt trong nhà như giặt giũ, dọn dẹp, rửa bát.",
                EnglishExample = "My brother and I share the household chores equally.",
                VietnameseTranslation = "Anh trai tôi và tôi chia sẻ việc nhà một cách đồng đều.",
                Cefr = "B1"
            },
            new()
            {
                Word = "habit",
                Topic = "Daily Life",
                PartOfSpeech = "noun",
                Ipa = "/ˈhæb.ɪt/",
                VietnameseDefinition = "Thói quen được hình thành qua việc lặp đi lặp lại thường xuyên.",
                EnglishExample = "Reading English news every day is a productive habit.",
                VietnameseTranslation = "Đọc tin tức tiếng Anh mỗi ngày là một thói quen hữu ích.",
                Cefr = "A2"
            },
            new()
            {
                Word = "hobby",
                Topic = "Daily Life",
                PartOfSpeech = "noun",
                Ipa = "/ˈhɑː.bi/",
                VietnameseDefinition = "Sở thích cá nhân trong thời gian rảnh rỗi.",
                EnglishExample = "Her favorite hobby is landscape photography.",
                VietnameseTranslation = "Sở thích yêu thích của cô ấy là chụp ảnh phong cảnh.",
                Cefr = "A1"
            },
            new()
            {
                Word = "schedule",
                Topic = "Daily Life",
                PartOfSpeech = "noun",
                Ipa = "/ˈskedʒ.uːl/",
                VietnameseDefinition = "Lịch trình, thời gian biểu sắp xếp công việc và sinh hoạt.",
                EnglishExample = "She follows a clear study schedule every weekday evening.",
                VietnameseTranslation = "Cô ấy tuân theo một lịch trình học tập rõ ràng vào mỗi tối trong tuần.",
                Cefr = "A2"
            },
            new()
            {
                Word = "convenient",
                Topic = "Daily Life",
                PartOfSpeech = "adjective",
                Ipa = "/kənˈviːn.jənt/",
                VietnameseDefinition = "Tiện lợi, thuận tiện và dễ sử dụng trong đời sống.",
                EnglishExample = "Online grocery delivery is very convenient for busy families.",
                VietnameseTranslation = "Dịch vụ giao hàng tạp hóa trực tuyến rất tiện lợi cho các gia đình bận rộn.",
                Cefr = "B1"
            },

            // 2. Work & Career (11 words)
            new()
            {
                Word = "colleague",
                Topic = "Work & Career",
                PartOfSpeech = "noun",
                Ipa = "/ˈkɑː.liːɡ/",
                VietnameseDefinition = "Đồng nghiệp làm việc cùng trong một cơ quan hoặc dự án.",
                EnglishExample = "My colleagues supported me warmly throughout the launch.",
                VietnameseTranslation = "Các đồng nghiệp đã hỗ trợ tôi nhiệt tình trong suốt đợt ra mắt.",
                Cefr = "A2"
            },
            new()
            {
                Word = "deadline",
                Topic = "Work & Career",
                PartOfSpeech = "noun",
                Ipa = "/ˈded.laɪn/",
                VietnameseDefinition = "Hạn chót phải hoàn thành một nhiệm vụ hoặc dự án.",
                EnglishExample = "The team worked diligently to meet the strict project deadline.",
                VietnameseTranslation = "Nhóm đã làm việc chăm chỉ để kịp hạn chót nghiêm ngặt của dự án.",
                Cefr = "B1"
            },
            new()
            {
                Word = "promotion",
                Topic = "Work & Career",
                PartOfSpeech = "noun",
                Ipa = "/prəˈmoʊ.ʃən/",
                VietnameseDefinition = "Sự thăng chức, thăng tiến lên vị trí cao hơn trong sự nghiệp.",
                EnglishExample = "He received a promotion to senior developer after outstanding performance.",
                VietnameseTranslation = "Anh ấy được thăng chức lên lập trình viên cao cấp sau thành tích xuất sắc.",
                Cefr = "B1"
            },
            new()
            {
                Word = "project",
                Topic = "Work & Career",
                PartOfSpeech = "noun",
                Ipa = "/ˈprɑː.dʒekt/",
                VietnameseDefinition = "Dự án, đề án có kế hoạch và mục tiêu cụ thể.",
                EnglishExample = "Our current project focuses on improving user retention.",
                VietnameseTranslation = "Dự án hiện tại của chúng tôi tập trung vào việc tăng tỷ lệ giữ chân người dùng.",
                Cefr = "A2"
            },
            new()
            {
                Word = "feedback",
                Topic = "Work & Career",
                PartOfSpeech = "noun",
                Ipa = "/ˈfiːd.bæk/",
                VietnameseDefinition = "Ý kiến phản hồi, nhận xét để cải thiện chất lượng công việc.",
                EnglishExample = "Constructive feedback from mentors helped her refine the proposal.",
                VietnameseTranslation = "Ý kiến phản hồi mang tính xây dựng từ người hướng dẫn đã giúp cô ấy hoàn thiện đề xuất.",
                Cefr = "B1"
            },
            new()
            {
                Word = "meeting",
                Topic = "Work & Career",
                PartOfSpeech = "noun",
                Ipa = "/ˈmiː.tɪŋ/",
                VietnameseDefinition = "Cuộc họp để trao đổi, thảo luận và thống nhất quyết định.",
                EnglishExample = "The weekly team meeting starts promptly at nine o'clock.",
                VietnameseTranslation = "Cuộc họp nhóm hàng tuần bắt đầu đúng chín giờ.",
                Cefr = "A1"
            },
            new()
            {
                Word = "interview",
                Topic = "Work & Career",
                PartOfSpeech = "noun",
                Ipa = "/ˈɪn.t̬ɚ.vjuː/",
                VietnameseDefinition = "Buổi phỏng vấn tuyển dụng hoặc trao đổi công việc.",
                EnglishExample = "She prepared thoroughly for her technical job interview.",
                VietnameseTranslation = "Cô ấy đã chuẩn bị kỹ lưỡng cho buổi phỏng vấn kỹ thuật xin việc.",
                Cefr = "A2"
            },
            new()
            {
                Word = "resume",
                Topic = "Work & Career",
                PartOfSpeech = "noun",
                Ipa = "/ˈrez.ə.meɪ/",
                VietnameseDefinition = "Sơ yếu lý lịch tóm tắt quá trình học tập và kinh nghiệm làm việc.",
                EnglishExample = "Keep your resume clear, concise, and focused on accomplishments.",
                VietnameseTranslation = "Hãy giữ bản sơ yếu lý lịch rõ ràng, ngắn gọn và tập trung vào các thành tựu.",
                Cefr = "B1"
            },
            new()
            {
                Word = "salary",
                Topic = "Work & Career",
                PartOfSpeech = "noun",
                Ipa = "/ˈsæl.ɚ.i/",
                VietnameseDefinition = "Tiền lương được chi trả định kỳ cho người lao động.",
                EnglishExample = "They offered a competitive starting salary with comprehensive benefits.",
                VietnameseTranslation = "Họ đã đưa ra mức lương khởi điểm cạnh tranh cùng chế độ phúc lợi toàn diện.",
                Cefr = "B1"
            },
            new()
            {
                Word = "collaborate",
                Topic = "Work & Career",
                PartOfSpeech = "verb",
                Ipa = "/kəˈlæb.ə.reɪt/",
                VietnameseDefinition = "Hợp tác, phối hợp làm việc cùng người khác để đạt mục tiêu chung.",
                EnglishExample = "Designers and engineers collaborate closely to ship reliable features.",
                VietnameseTranslation = "Các nhà thiết kế và kỹ sư hợp tác chặt chẽ để phát hành các tính năng ổn định.",
                Cefr = "B2"
            },
            new()
            {
                Word = "negotiate",
                Topic = "Work & Career",
                PartOfSpeech = "verb",
                Ipa = "/nəˈɡoʊ.ʃi.eɪt/",
                VietnameseDefinition = "Đàm phán, thương lượng để đi đến thỏa thuận.",
                EnglishExample = "Candidates should learn how to negotiate terms professionally.",
                VietnameseTranslation = "Ứng viên nên học cách đàm phán các điều khoản một cách chuyên nghiệp.",
                Cefr = "B2"
            },

            // 3. Travel & Tourism (11 words)
            new()
            {
                Word = "luggage",
                Topic = "Travel & Tourism",
                PartOfSpeech = "noun",
                Ipa = "/ˈlʌɡ.ɪdʒ/",
                VietnameseDefinition = "Hành lý, túi xách mang theo trong chuyến đi.",
                EnglishExample = "Please ensure your luggage does not exceed the weight limit.",
                VietnameseTranslation = "Vui lòng đảm bảo hành lý của bạn không vượt quá giới hạn trọng lượng.",
                Cefr = "A2"
            },
            new()
            {
                Word = "boarding",
                Topic = "Travel & Tourism",
                PartOfSpeech = "noun",
                Ipa = "/ˈbɔːr.dɪŋ/",
                VietnameseDefinition = "Việc lên máy bay, tàu hỏa hoặc phương tiện di chuyển.",
                EnglishExample = "Boarding begins thirty minutes prior to departure time.",
                VietnameseTranslation = "Việc lên máy bay bắt đầu ba mươi phút trước giờ khởi hành.",
                Cefr = "A2"
            },
            new()
            {
                Word = "passport",
                Topic = "Travel & Tourism",
                PartOfSpeech = "noun",
                Ipa = "/ˈpæs.pɔːrt/",
                VietnameseDefinition = "Hộ chiếu chính thức dùng để xuất nhập cảnh quốc tế.",
                EnglishExample = "Keep your passport in a safe and easily accessible pocket.",
                VietnameseTranslation = "Hãy giữ hộ chiếu của bạn ở ngăn an toàn và dễ lấy.",
                Cefr = "A1"
            },
            new()
            {
                Word = "destination",
                Topic = "Travel & Tourism",
                PartOfSpeech = "noun",
                Ipa = "/ˌdes.təˈneɪ.ʃən/",
                VietnameseDefinition = "Điểm đến của một hành trình du lịch hoặc di chuyển.",
                EnglishExample = "Da Lat is a beloved holiday destination for nature enthusiasts.",
                VietnameseTranslation = "Đà Lạt là điểm đến nghỉ dưỡng được yêu thích của những người say mê thiên nhiên.",
                Cefr = "B1"
            },
            new()
            {
                Word = "souvenir",
                Topic = "Travel & Tourism",
                PartOfSpeech = "noun",
                Ipa = "/ˌsuː.vəˈnɪr/",
                VietnameseDefinition = "Quà lưu niệm mua để ghi nhớ về một chuyến đi.",
                EnglishExample = "I bought handcrafted souvenirs for my family at the night market.",
                VietnameseTranslation = "Tôi đã mua những món quà lưu niệm thủ công cho gia đình tại chợ đêm.",
                Cefr = "A2"
            },
            new()
            {
                Word = "itinerary",
                Topic = "Travel & Tourism",
                PartOfSpeech = "noun",
                Ipa = "/aɪˈtɪn.ə.rer.i/",
                VietnameseDefinition = "Lịch trình chi tiết các địa điểm và hoạt động trong chuyến đi.",
                EnglishExample = "The travel agency organized a flexible five-day travel itinerary.",
                VietnameseTranslation = "Công ty lữ hành đã sắp xếp một lịch trình du lịch năm ngày linh hoạt.",
                Cefr = "B2"
            },
            new()
            {
                Word = "reservation",
                Topic = "Travel & Tourism",
                PartOfSpeech = "noun",
                Ipa = "/ˌrez.ɚˈveɪ.ʃən/",
                VietnameseDefinition = "Sự đặt trước phòng khách sạn, vé máy bay hoặc bàn ăn.",
                EnglishExample = "We made a hotel reservation two weeks in advance.",
                VietnameseTranslation = "Chúng tôi đã đặt phòng khách sạn trước hai tuần.",
                Cefr = "B1"
            },
            new()
            {
                Word = "explore",
                Topic = "Travel & Tourism",
                PartOfSpeech = "verb",
                Ipa = "/ɪkˈsplɔːr/",
                VietnameseDefinition = "Khám phá, tìm hiểu những địa danh mới.",
                EnglishExample = "We walked for hours to explore the ancient alleys of Hoi An.",
                VietnameseTranslation = "Chúng tôi đã đi bộ hàng giờ để khám phá những con ngõ cổ kính ở Hội An.",
                Cefr = "A2"
            },
            new()
            {
                Word = "journey",
                Topic = "Travel & Tourism",
                PartOfSpeech = "noun",
                Ipa = "/ˈdʒɝː.ni/",
                VietnameseDefinition = "Chặng đường, chuyến hành trình từ nơi này đến nơi khác.",
                EnglishExample = "The train journey offered stunning views of the coastline.",
                VietnameseTranslation = "Chuyến đi bằng tàu hỏa mang đến khung cảnh bờ biển tuyệt đẹp.",
                Cefr = "B1"
            },
            new()
            {
                Word = "accommodation",
                Topic = "Travel & Tourism",
                PartOfSpeech = "noun",
                Ipa = "/əˌkɑː.məˈdeɪ.ʃən/",
                VietnameseDefinition = "Chỗ ở, nơi lưu trú như khách sạn hoặc nhà nghỉ khi đi du lịch.",
                EnglishExample = "We booked affordable accommodation near the city center.",
                VietnameseTranslation = "Chúng tôi đã đặt chỗ ở giá hợp lý gần trung tâm thành phố.",
                Cefr = "B1"
            },
            new()
            {
                Word = "departure",
                Topic = "Travel & Tourism",
                PartOfSpeech = "noun",
                Ipa = "/dɪˈpɑːr.tʃɚ/",
                VietnameseDefinition = "Sự khởi hành, thời điểm tàu hoặc máy bay rời bến.",
                EnglishExample = "Passengers should arrive two hours before departure.",
                VietnameseTranslation = "Hành khách nên có mặt trước giờ khởi hành hai tiếng.",
                Cefr = "A2"
            },

            // 4. Education & Learning (11 words)
            new()
            {
                Word = "academy",
                Topic = "Education & Learning",
                PartOfSpeech = "noun",
                Ipa = "/əˈkæd.ə.mi/",
                VietnameseDefinition = "Học viện, trường đào tạo chuyên sâu về một lĩnh vực.",
                EnglishExample = "She enrolled in a prestigious language academy in Cambridge.",
                VietnameseTranslation = "Cô ấy đã theo học tại một học viện ngôn ngữ danh tiếng ở Cambridge.",
                Cefr = "B1"
            },
            new()
            {
                Word = "assignment",
                Topic = "Education & Learning",
                PartOfSpeech = "noun",
                Ipa = "/əˈsaɪn.mənt/",
                VietnameseDefinition = "Bài tập lớn hoặc nhiệm vụ được giao trong khóa học.",
                EnglishExample = "Students must submit their grammar assignment by Friday midnight.",
                VietnameseTranslation = "Sinh viên phải nộp bài tập ngữ pháp trước nửa đêm thứ Sáu.",
                Cefr = "A2"
            },
            new()
            {
                Word = "lecture",
                Topic = "Education & Learning",
                PartOfSpeech = "noun",
                Ipa = "/ˈlek.tʃɚ/",
                VietnameseDefinition = "Bài giảng học thuật do giảng viên trình bày trước lớp học.",
                EnglishExample = "The professor gave an inspiring lecture on linguistics.",
                VietnameseTranslation = "Giáo sư đã có một bài giảng truyền cảm hứng về ngôn ngữ học.",
                Cefr = "B1"
            },
            new()
            {
                Word = "comprehension",
                Topic = "Education & Learning",
                PartOfSpeech = "noun",
                Ipa = "/ˌkɑːm.prəˈhen.ʃən/",
                VietnameseDefinition = "Khả năng đọc hiểu hoặc nghe hiểu nội dung ngôn ngữ.",
                EnglishExample = "Daily reading practice dramatically improves text comprehension.",
                VietnameseTranslation = "Luyện đọc mỗi ngày giúp cải thiện rõ rệt khả năng đọc hiểu văn bản.",
                Cefr = "B2"
            },
            new()
            {
                Word = "research",
                Topic = "Education & Learning",
                PartOfSpeech = "noun",
                Ipa = "/ˈriː.sɝːtʃ/",
                VietnameseDefinition = "Nghiên cứu học thuật nhằm khám phá và phân tích tri thức mới.",
                EnglishExample = "Academic research requires accurate citations and objective evidence.",
                VietnameseTranslation = "Nghiên cứu học thuật đòi hỏi trích dẫn chính xác và bằng chứng khách quan.",
                Cefr = "B1"
            },
            new()
            {
                Word = "vocabulary",
                Topic = "Education & Learning",
                PartOfSpeech = "noun",
                Ipa = "/vəˈkæb.jə.ler.i/",
                VietnameseDefinition = "Vốn từ vựng, tập hợp các từ trong một ngôn ngữ.",
                EnglishExample = "Expanding your vocabulary helps you express complex ideas clearly.",
                VietnameseTranslation = "Mở rộng vốn từ vựng giúp bạn diễn đạt những ý tưởng phức tạp một cách rõ ràng.",
                Cefr = "A1"
            },
            new()
            {
                Word = "revise",
                Topic = "Education & Learning",
                PartOfSpeech = "verb",
                Ipa = "/rɪˈvaɪz/",
                VietnameseDefinition = "Ôn tập lại kiến thức đã học trước kỳ thi hoặc kiểm tra.",
                EnglishExample = "You should revise key grammar rules before taking the placement test.",
                VietnameseTranslation = "Bạn nên ôn tập lại các quy tắc ngữ pháp trọng tâm trước khi làm bài kiểm tra đầu vào.",
                Cefr = "B1"
            },
            new()
            {
                Word = "certificate",
                Topic = "Education & Learning",
                PartOfSpeech = "noun",
                Ipa = "/sɚˈtɪf.ə.kət/",
                VietnameseDefinition = "Chứng chỉ hoặc chứng nhận hoàn thành khóa học.",
                EnglishExample = "She received a certificate of achievement upon completing the course.",
                VietnameseTranslation = "Cô ấy đã nhận được chứng nhận thành tích sau khi hoàn thành khóa học.",
                Cefr = "B1"
            },
            new()
            {
                Word = "campus",
                Topic = "Education & Learning",
                PartOfSpeech = "noun",
                Ipa = "/ˈkæm.pəs/",
                VietnameseDefinition = "Khuôn viên trường đại học hoặc cao đẳng.",
                EnglishExample = "The university campus has modern libraries and study gardens.",
                VietnameseTranslation = "Khuôn viên trường đại học có các thư viện hiện đại và vườn tự học.",
                Cefr = "A2"
            },
            new()
            {
                Word = "scholarship",
                Topic = "Education & Learning",
                PartOfSpeech = "noun",
                Ipa = "/ˈskɑː.lɚ.ʃɪp/",
                VietnameseDefinition = "Học bổng hỗ trợ tài chính cho sinh viên có thành tích tốt.",
                EnglishExample = "She earned a full scholarship to study computer science abroad.",
                VietnameseTranslation = "Cô ấy đã giành được học bổng toàn phần để du học ngành khoa học máy tính.",
                Cefr = "B1"
            },
            new()
            {
                Word = "curriculum",
                Topic = "Education & Learning",
                PartOfSpeech = "noun",
                Ipa = "/kəˈrɪk.jə.ləm/",
                VietnameseDefinition = "Chương trình giảng dạy gồm các môn học và nội dung đào tạo.",
                EnglishExample = "The updated curriculum balances theory with practical projects.",
                VietnameseTranslation = "Chương trình giảng dạy mới cân bằng giữa lý thuyết và các dự án thực hành.",
                Cefr = "B2"
            },

            // 5. Health & Wellness (11 words)
            new()
            {
                Word = "nutrition",
                Topic = "Health & Wellness",
                PartOfSpeech = "noun",
                Ipa = "/nuːˈtrɪʃ.ən/",
                VietnameseDefinition = "Dinh dưỡng, quá trình cung cấp dưỡng chất cho cơ thể.",
                EnglishExample = "Good nutrition plays an essential role in maintaining immunity.",
                VietnameseTranslation = "Dinh dưỡng tốt đóng vai trò thiết yếu trong việc duy trì khả năng miễn dịch.",
                Cefr = "B1"
            },
            new()
            {
                Word = "exercise",
                Topic = "Health & Wellness",
                PartOfSpeech = "noun",
                Ipa = "/ˈek.sɚ.saɪz/",
                VietnameseDefinition = "Hoạt động thể dục rèn luyện thể chất và sức khỏe.",
                EnglishExample = "Regular exercise reduces stress and improves cardiovascular health.",
                VietnameseTranslation = "Tập thể dục đều đặn giúp giảm căng thẳng và cải thiện sức khỏe tim mạch.",
                Cefr = "A1"
            },
            new()
            {
                Word = "symptom",
                Topic = "Health & Wellness",
                PartOfSpeech = "noun",
                Ipa = "/ˈsɪmp.təm/",
                VietnameseDefinition = "Triệu chứng cho thấy sự hiện diện của một vấn đề sức khỏe.",
                EnglishExample = "Fever and fatigue are common symptoms of seasonal flu.",
                VietnameseTranslation = "Sốt và mệt mỏi là những triệu chứng phổ biến của bệnh cúm mùa.",
                Cefr = "B1"
            },
            new()
            {
                Word = "recovery",
                Topic = "Health & Wellness",
                PartOfSpeech = "noun",
                Ipa = "/rɪˈkʌv.ɚ.i/",
                VietnameseDefinition = "Sự hồi phục thể trạng hoặc sức khỏe sau khi ốm hoặc chấn thương.",
                EnglishExample = "Proper sleep and hydration accelerate physical recovery.",
                VietnameseTranslation = "Ngủ đủ giấc và uống đủ nước giúp đẩy nhanh quá trình hồi phục thể chất.",
                Cefr = "B2"
            },
            new()
            {
                Word = "prescription",
                Topic = "Health & Wellness",
                PartOfSpeech = "noun",
                Ipa = "/prɪˈskrɪp.ʃən/",
                VietnameseDefinition = "Đơn thuốc do bác sĩ kê để điều trị bệnh.",
                EnglishExample = "The doctor wrote a prescription for pain relief medication.",
                VietnameseTranslation = "Bác sĩ đã kê đơn thuốc giảm đau.",
                Cefr = "B2"
            },
            new()
            {
                Word = "balanced",
                Topic = "Health & Wellness",
                PartOfSpeech = "adjective",
                Ipa = "/ˈbæl.ənst/",
                VietnameseDefinition = "Cân bằng, hài hòa giữa các thành phần dinh dưỡng hoặc lối sống.",
                EnglishExample = "A balanced diet contains fresh vegetables, whole grains, and protein.",
                VietnameseTranslation = "Chế độ ăn cân bằng bao gồm rau tươi, ngũ cốc nguyên hạt và đạm.",
                Cefr = "B1"
            },
            new()
            {
                Word = "hygiene",
                Topic = "Health & Wellness",
                PartOfSpeech = "noun",
                Ipa = "/ˈhaɪ.dʒiːn/",
                VietnameseDefinition = "Vệ sinh cá nhân và môi trường để phòng ngừa bệnh tật.",
                EnglishExample = "Practicing good hand hygiene prevents the spread of bacteria.",
                VietnameseTranslation = "Thực hiện vệ sinh tay tốt giúp ngăn chặn sự lây lan của vi khuẩn.",
                Cefr = "B2"
            },
            new()
            {
                Word = "mental",
                Topic = "Health & Wellness",
                PartOfSpeech = "adjective",
                Ipa = "/ˈmen.təl/",
                VietnameseDefinition = "Thuộc về tâm trí, tinh thần hoặc tâm lý.",
                EnglishExample = "Mental well-being is just as vital as physical fitness.",
                VietnameseTranslation = "Sức khỏe tinh thần cũng quan trọng không kém gì thể lực.",
                Cefr = "B1"
            },
            new()
            {
                Word = "endurance",
                Topic = "Health & Wellness",
                PartOfSpeech = "noun",
                Ipa = "/ɪnˈdʊr.əns/",
                VietnameseDefinition = "Sức bền, khả năng chịu đựng hoạt động cường độ cao trong thời gian dài.",
                EnglishExample = "Long-distance cycling requires exceptional physical endurance.",
                VietnameseTranslation = "Đạp xe đường dài đòi hỏi sức bền thể lực đặc biệt.",
                Cefr = "B2"
            },
            new()
            {
                Word = "hydration",
                Topic = "Health & Wellness",
                PartOfSpeech = "noun",
                Ipa = "/haɪˈdreɪ.ʃən/",
                VietnameseDefinition = "Sự cung cấp và duy trì đủ nước cho cơ thể.",
                EnglishExample = "Proper hydration keeps your mind sharp during long study sessions.",
                VietnameseTranslation = "Uống đủ nước giúp tinh thần minh mẫn trong các buổi học kéo dài.",
                Cefr = "B2"
            },
            new()
            {
                Word = "immunity",
                Topic = "Health & Wellness",
                PartOfSpeech = "noun",
                Ipa = "/ɪˈmjuː.nə.ti/",
                VietnameseDefinition = "Khả năng miễn dịch tự nhiên của cơ thể trước bệnh tật.",
                EnglishExample = "Adequate sleep and vitamins help strengthen your immunity.",
                VietnameseTranslation = "Ngủ đủ giấc và bổ sung vitamin giúp tăng cường khả năng miễn dịch.",
                Cefr = "B2"
            },

            // 6. Technology & Society (11 words)
            new()
            {
                Word = "algorithm",
                Topic = "Technology & Society",
                PartOfSpeech = "noun",
                Ipa = "/ˈæl.ɡə.rɪ.ðəm/",
                VietnameseDefinition = "Thuật toán, tập hợp các bước xử lý dữ liệu và giải quyết bài toán.",
                EnglishExample = "Search engines use a sophisticated algorithm to rank web pages.",
                VietnameseTranslation = "Các công cụ tìm kiếm sử dụng thuật toán phức tạp để xếp hạng các trang web.",
                Cefr = "B2"
            },
            new()
            {
                Word = "privacy",
                Topic = "Technology & Society",
                PartOfSpeech = "noun",
                Ipa = "/ˈpraɪ.və.si/",
                VietnameseDefinition = "Quyền riêng tư, bảo vệ thông tin cá nhân trên không gian mạng.",
                EnglishExample = "Always check app permissions to protect your online privacy.",
                VietnameseTranslation = "Hãy luôn kiểm tra quyền ứng dụng để bảo vệ sự riêng tư trực tuyến của bạn.",
                Cefr = "B1"
            },
            new()
            {
                Word = "device",
                Topic = "Technology & Society",
                PartOfSpeech = "noun",
                Ipa = "/dɪˈvaɪs/",
                VietnameseDefinition = "Thiết bị điện tử như điện thoại, máy tính bảng hoặc máy tính.",
                EnglishExample = "Users can synchronize study progress across multiple mobile devices.",
                VietnameseTranslation = "Người dùng có thể đồng bộ hóa tiến độ học tập trên nhiều thiết bị di động.",
                Cefr = "A2"
            },
            new()
            {
                Word = "network",
                Topic = "Technology & Society",
                PartOfSpeech = "noun",
                Ipa = "/ˈnet.wɝːk/",
                VietnameseDefinition = "Mạng lưới kết nối máy tính hoặc mạng lưới liên lạc xã hội.",
                EnglishExample = "A reliable network connection ensures uninterrupted learning sessions.",
                VietnameseTranslation = "Kết nối mạng ổn định đảm bảo các buổi học không bị gián đoạn.",
                Cefr = "A2"
            },
            new()
            {
                Word = "innovation",
                Topic = "Technology & Society",
                PartOfSpeech = "noun",
                Ipa = "/ˌɪn.əˈveɪ.ʃən/",
                VietnameseDefinition = "Sự đổi mới, sáng tạo mang tính đột phá trong công nghệ và xã hội.",
                EnglishExample = "Technological innovation has transformed modern education.",
                VietnameseTranslation = "Sự đổi mới công nghệ đã làm thay đổi nền giáo dục hiện đại.",
                Cefr = "B2"
            },
            new()
            {
                Word = "artificial",
                Topic = "Technology & Society",
                PartOfSpeech = "adjective",
                Ipa = "/ˌɑːr.t̬əˈfɪʃ.əl/",
                VietnameseDefinition = "Nhân tạo, do con người chế tạo chứ không xuất hiện tự nhiên.",
                EnglishExample = "Artificial intelligence offers adaptive assistance to language learners.",
                VietnameseTranslation = "Trí tuệ nhân tạo mang đến sự hỗ trợ thích ứng cho người học ngoại ngữ.",
                Cefr = "B1"
            },
            new()
            {
                Word = "digital",
                Topic = "Technology & Society",
                PartOfSpeech = "adjective",
                Ipa = "/ˈdɪdʒ.ə.t̬əl/",
                VietnameseDefinition = "Thuộc về kỹ thuật số, dữ liệu điện tử.",
                EnglishExample = "Digital flashcards make reviewing vocabulary fast and convenient.",
                VietnameseTranslation = "Thẻ ghi nhớ kỹ thuật số giúp việc ôn tập từ vựng nhanh chóng và thuận tiện.",
                Cefr = "A2"
            },
            new()
            {
                Word = "connection",
                Topic = "Technology & Society",
                PartOfSpeech = "noun",
                Ipa = "/kəˈnek.ʃən/",
                VietnameseDefinition = "Sự liên kết, kết nối giữa người với người hoặc giữa các thiết bị.",
                EnglishExample = "Online forums create a strong connection among self-taught students.",
                VietnameseTranslation = "Các diễn đàn trực tuyến tạo sự kết nối mạnh mẽ giữa những học viên tự học.",
                Cefr = "A2"
            },
            new()
            {
                Word = "software",
                Topic = "Technology & Society",
                PartOfSpeech = "noun",
                Ipa = "/ˈsɑːft.wer/",
                VietnameseDefinition = "Phần mềm máy tính hoặc chương trình chạy trên thiết bị thông minh.",
                EnglishExample = "Educational software provides instant feedback on grammar exercises.",
                VietnameseTranslation = "Phần mềm giáo dục cung cấp phản hồi tức thì cho các bài tập ngữ pháp.",
                Cefr = "A2"
            },
            new()
            {
                Word = "cybersecurity",
                Topic = "Technology & Society",
                PartOfSpeech = "noun",
                Ipa = "/ˌsaɪ.bɚ.sɪˈkjʊr.ə.t̬i/",
                VietnameseDefinition = "An ninh mạng, việc bảo vệ hệ thống và dữ liệu khỏi tấn công số.",
                EnglishExample = "Strong passwords are a basic rule of personal cybersecurity.",
                VietnameseTranslation = "Mật khẩu mạnh là nguyên tắc cơ bản của an ninh mạng cá nhân.",
                Cefr = "B2"
            },
            new()
            {
                Word = "automation",
                Topic = "Technology & Society",
                PartOfSpeech = "noun",
                Ipa = "/ˌɑː.t̬əˈmeɪ.ʃən/",
                VietnameseDefinition = "Sự tự động hóa quy trình bằng máy móc hoặc phần mềm.",
                EnglishExample = "Test automation saves hours of repetitive checking before each release.",
                VietnameseTranslation = "Tự động hóa kiểm thử giúp tiết kiệm nhiều giờ rà soát lặp lại trước mỗi đợt phát hành.",
                Cefr = "B2"
            },

            // 7. Finance & Business (11 words)
            new()
            {
                Word = "budget",
                Topic = "Finance & Business",
                PartOfSpeech = "noun",
                Ipa = "/ˈbʌdʒ.ɪt/",
                VietnameseDefinition = "Ngân sách, kế hoạch chi tiêu dự kiến trong một khoảng thời gian.",
                EnglishExample = "Students can manage their monthly budget using a simple spreadsheet.",
                VietnameseTranslation = "Sinh viên có thể quản lý ngân sách hàng tháng bằng một bảng tính đơn giản.",
                Cefr = "A2"
            },
            new()
            {
                Word = "invoice",
                Topic = "Finance & Business",
                PartOfSpeech = "noun",
                Ipa = "/ˈɪn.vɔɪs/",
                VietnameseDefinition = "Hóa đơn yêu cầu thanh toán cho hàng hóa hoặc dịch vụ đã cung cấp.",
                EnglishExample = "Please verify the total amount on the invoice before paying.",
                VietnameseTranslation = "Vui lòng kiểm tra tổng số tiền trên hóa đơn trước khi thanh toán.",
                Cefr = "B1"
            },
            new()
            {
                Word = "revenue",
                Topic = "Finance & Business",
                PartOfSpeech = "noun",
                Ipa = "/ˈrev.ə.nuː/",
                VietnameseDefinition = "Doanh thu, tổng số tiền thu được từ hoạt động kinh doanh.",
                EnglishExample = "Annual revenue increased steadily after launching the new service.",
                VietnameseTranslation = "Doanh thu hàng năm tăng đều sau khi ra mắt dịch vụ mới.",
                Cefr = "B2"
            },
            new()
            {
                Word = "investment",
                Topic = "Finance & Business",
                PartOfSpeech = "noun",
                Ipa = "/ɪnˈvest.mənt/",
                VietnameseDefinition = "Khoản đầu tư tài chính, thời gian hoặc công sức để thu lợi ích lâu dài.",
                EnglishExample = "Learning a second language is a valuable long-term investment.",
                VietnameseTranslation = "Học ngoại ngữ thứ hai là một khoản đầu tư dài hạn đầy giá trị.",
                Cefr = "B1"
            },
            new()
            {
                Word = "transaction",
                Topic = "Finance & Business",
                PartOfSpeech = "noun",
                Ipa = "/trænˈzæk.ʃən/",
                VietnameseDefinition = "Giao dịch mua bán, chuyển tiền hoặc trao đổi dịch vụ.",
                EnglishExample = "Every online transaction is recorded with a unique reference code.",
                VietnameseTranslation = "Mọi giao dịch trực tuyến đều được ghi nhận bằng một mã tham chiếu riêng.",
                Cefr = "B1"
            },
            new()
            {
                Word = "expense",
                Topic = "Finance & Business",
                PartOfSpeech = "noun",
                Ipa = "/ɪkˈspens/",
                VietnameseDefinition = "Chi phí, khoản tiền phải chi ra cho một mục đích nào đó.",
                EnglishExample = "Tracking daily expenses helps you save more money each month.",
                VietnameseTranslation = "Theo dõi chi phí hàng ngày giúp bạn tiết kiệm nhiều tiền hơn mỗi tháng.",
                Cefr = "A2"
            },
            new()
            {
                Word = "profit",
                Topic = "Finance & Business",
                PartOfSpeech = "noun",
                Ipa = "/ˈprɑː.fɪt/",
                VietnameseDefinition = "Lợi nhuận thu được sau khi lấy doanh thu trừ đi chi phí.",
                EnglishExample = "The small cafe earned a modest profit in its first quarter.",
                VietnameseTranslation = "Quán cà phê nhỏ đã thu được khoản lợi nhuận khiêm tốn trong quý đầu tiên.",
                Cefr = "A2"
            },
            new()
            {
                Word = "contract",
                Topic = "Finance & Business",
                PartOfSpeech = "noun",
                Ipa = "/ˈkɑːn.trækt/",
                VietnameseDefinition = "Hợp đồng thỏa thuận có giá trị pháp lý giữa các bên.",
                EnglishExample = "Read every clause of the contract carefully before signing.",
                VietnameseTranslation = "Hãy đọc kỹ từng điều khoản của hợp đồng trước khi ký.",
                Cefr = "B1"
            },
            new()
            {
                Word = "strategy",
                Topic = "Finance & Business",
                PartOfSpeech = "noun",
                Ipa = "/ˈstræt̬.ə.dʒi/",
                VietnameseDefinition = "Chiến lược, kế hoạch dài hạn nhằm đạt được mục tiêu quan trọng.",
                EnglishExample = "A clear marketing strategy helps small brands reach new customers.",
                VietnameseTranslation = "Một chiến lược tiếp thị rõ ràng giúp thương hiệu nhỏ tiếp cận khách hàng mới.",
                Cefr = "B1"
            },
            new()
            {
                Word = "stakeholder",
                Topic = "Finance & Business",
                PartOfSpeech = "noun",
                Ipa = "/ˈsteɪkˌhoʊl.dɚ/",
                VietnameseDefinition = "Bên liên quan có quyền lợi hoặc chịu ảnh hưởng từ một dự án.",
                EnglishExample = "We shared the progress report with every key stakeholder.",
                VietnameseTranslation = "Chúng tôi đã chia sẻ báo cáo tiến độ với tất cả các bên liên quan chính.",
                Cefr = "C1"
            },
            new()
            {
                Word = "benchmark",
                Topic = "Finance & Business",
                PartOfSpeech = "noun",
                Ipa = "/ˈbentʃ.mɑːrk/",
                VietnameseDefinition = "Chuẩn so sánh, mốc đánh giá chất lượng hoặc hiệu suất.",
                EnglishExample = "Last year's score serves as a useful benchmark for the team.",
                VietnameseTranslation = "Điểm số năm ngoái đóng vai trò là chuẩn so sánh hữu ích cho cả nhóm.",
                Cefr = "C1"
            },

            // 8. Environment & Culture (11 words)
            new()
            {
                Word = "sustainable",
                Topic = "Environment & Culture",
                PartOfSpeech = "adjective",
                Ipa = "/səˈsteɪ.nə.bəl/",
                VietnameseDefinition = "Bền vững, duy trì được lâu dài mà không gây hại cho môi trường.",
                EnglishExample = "Using public transport is a more sustainable way to travel.",
                VietnameseTranslation = "Sử dụng phương tiện công cộng là cách đi lại bền vững hơn.",
                Cefr = "B2"
            },
            new()
            {
                Word = "renewable",
                Topic = "Environment & Culture",
                PartOfSpeech = "adjective",
                Ipa = "/rɪˈnuː.ə.bəl/",
                VietnameseDefinition = "Có thể tái tạo được như năng lượng mặt trời hoặc năng lượng gió.",
                EnglishExample = "Solar and wind are popular sources of renewable energy.",
                VietnameseTranslation = "Năng lượng mặt trời và gió là những nguồn năng lượng tái tạo phổ biến.",
                Cefr = "B2"
            },
            new()
            {
                Word = "pollution",
                Topic = "Environment & Culture",
                PartOfSpeech = "noun",
                Ipa = "/pəˈluː.ʃən/",
                VietnameseDefinition = "Sự ô nhiễm không khí, nước hoặc đất do tác động xấu.",
                EnglishExample = "Planting more urban trees helps reduce air pollution.",
                VietnameseTranslation = "Trồng thêm cây xanh đô thị giúp giảm ô nhiễm không khí.",
                Cefr = "A2"
            },
            new()
            {
                Word = "climate",
                Topic = "Environment & Culture",
                PartOfSpeech = "noun",
                Ipa = "/ˈklaɪ.mət/",
                VietnameseDefinition = "Khí hậu đặc trưng của một vùng trong thời gian dài.",
                EnglishExample = "Vietnam has a tropical climate with distinct wet and dry seasons.",
                VietnameseTranslation = "Việt Nam có khí hậu nhiệt đới với mùa mưa và mùa khô rõ rệt.",
                Cefr = "A2"
            },
            new()
            {
                Word = "heritage",
                Topic = "Environment & Culture",
                PartOfSpeech = "noun",
                Ipa = "/ˈher.ɪ.t̬ɪdʒ/",
                VietnameseDefinition = "Di sản văn hóa hoặc thiên nhiên được truyền lại qua các thế hệ.",
                EnglishExample = "Hoi An Ancient Town is recognized as a world heritage site.",
                VietnameseTranslation = "Phố cổ Hội An được công nhận là di sản thế giới.",
                Cefr = "B2"
            },
            new()
            {
                Word = "tradition",
                Topic = "Environment & Culture",
                PartOfSpeech = "noun",
                Ipa = "/trəˈdɪʃ.ən/",
                VietnameseDefinition = "Truyền thống, phong tục lâu đời của một cộng đồng hoặc dân tộc.",
                EnglishExample = "Gathering with family for Tet is a cherished Vietnamese tradition.",
                VietnameseTranslation = "Sum họp gia đình vào dịp Tết là một truyền thống quý giá của người Việt.",
                Cefr = "A2"
            },
            new()
            {
                Word = "festival",
                Topic = "Environment & Culture",
                PartOfSpeech = "noun",
                Ipa = "/ˈfes.tə.vəl/",
                VietnameseDefinition = "Lễ hội cộng đồng gắn với văn hóa, âm nhạc hoặc dịp kỷ niệm.",
                EnglishExample = "The lantern festival attracts thousands of visitors every month.",
                VietnameseTranslation = "Lễ hội đèn lồng thu hút hàng nghìn du khách mỗi tháng.",
                Cefr = "A1"
            },
            new()
            {
                Word = "community",
                Topic = "Environment & Culture",
                PartOfSpeech = "noun",
                Ipa = "/kəˈmjuː.nə.ti/",
                VietnameseDefinition = "Cộng đồng gồm những người sống chung hoặc chia sẻ cùng mối quan tâm.",
                EnglishExample = "An active learner community motivates students to practice regularly.",
                VietnameseTranslation = "Một cộng đồng người học năng động tạo động lực cho sinh viên luyện tập thường xuyên.",
                Cefr = "A2"
            },
            new()
            {
                Word = "volunteer",
                Topic = "Environment & Culture",
                PartOfSpeech = "verb",
                Ipa = "/ˌvɑː.lənˈtɪr/",
                VietnameseDefinition = "Tình nguyện tham gia công việc hữu ích mà không nhận thù lao.",
                EnglishExample = "Many students volunteer to clean local beaches on weekends.",
                VietnameseTranslation = "Nhiều sinh viên tình nguyện dọn dẹp bãi biển địa phương vào cuối tuần.",
                Cefr = "B1"
            },
            new()
            {
                Word = "biodiversity",
                Topic = "Environment & Culture",
                PartOfSpeech = "noun",
                Ipa = "/ˌbaɪ.oʊ.daɪˈvɝː.sə.t̬i/",
                VietnameseDefinition = "Đa dạng sinh học, sự phong phú của các loài sinh vật trong tự nhiên.",
                EnglishExample = "National parks play a vital role in protecting biodiversity.",
                VietnameseTranslation = "Các vườn quốc gia đóng vai trò thiết yếu trong việc bảo vệ đa dạng sinh học.",
                Cefr = "C1"
            },
            new()
            {
                Word = "conservation",
                Topic = "Environment & Culture",
                PartOfSpeech = "noun",
                Ipa = "/ˌkɑːn.sɚˈveɪ.ʃən/",
                VietnameseDefinition = "Sự bảo tồn tài nguyên thiên nhiên và động thực vật hoang dã.",
                EnglishExample = "Water conservation is essential during long dry seasons.",
                VietnameseTranslation = "Tiết kiệm và bảo tồn nước là điều thiết yếu trong các mùa khô kéo dài.",
                Cefr = "B2"
            }
        };

        var existingKeys = (await db.VocabularyWords
            .AsNoTracking()
            .Select(w => new { Word = w.Word.ToLower(), Pos = w.PartOfSpeech.ToLower() })
            .ToListAsync())
            .Select(w => $"{w.Word}|{w.Pos}")
            .ToHashSet(StringComparer.Ordinal);

        var missing = words
            .Where(w => !existingKeys.Contains($"{w.Word.ToLowerInvariant()}|{w.PartOfSpeech.ToLowerInvariant()}"))
            .ToList();

        if (missing.Count == 0)
        {
            return;
        }

        db.VocabularyWords.AddRange(missing);
        await db.SaveChangesAsync();
    }

    private static async Task SeedGrammarAsync(AppDbContext db)
    {
        if (await db.GrammarTopics.AnyAsync())
        {
            return;
        }

        var topics = new List<GrammarTopic>
        {
            // Topic 1 - A1
            new()
            {
                Title = "Hiện tại đơn (Present Simple)",
                Cefr = "A1",
                Order = 1,
                Summary = "Diễn tả thói quen lặp đi lặp lại hàng ngày, sự thật hiển nhiên hoặc thời gian biểu cố định.",
                Explanation = "1. Cấu trúc:\n- Khẳng định: S + V(s/es) (Chủ ngữ he/she/it hoặc danh từ số ít thêm -s/-es; I/you/we/they giữ nguyên động từ nguyên mẫu).\n- Phủ định: S + do/does + not + V_inf.\n- Nghi vấn: Do/Does + S + V_inf?\n\n2. Dấu hiệu nhận biết:\nCác trạng từ chỉ tần suất: always, usually, often, sometimes, rarely, never; các cụm từ: every day, every week, once a month.",
                Examples = "- I study English every single evening. (Tôi học tiếng Anh mỗi buổi tối.)\n- She works in a general hospital in Hanoi. (Cô ấy làm việc tại một bệnh viện đa khoa ở Hà Nội.)\n- The sun rises in the east and sets in the west. (Mặt trời mọc ở hướng đông và lặn ở hướng tây.)",
                Questions =
                [
                    new()
                    {
                        Order = 1,
                        Prompt = "She ___ to the local library every Saturday morning.",
                        OptionsJson = JsonSerializer.Serialize(new[] { "goes", "go", "going", "gone" }),
                        Answer = "goes",
                        Explanation = "Chủ ngữ ngôi thứ ba số ít 'She' ở thì hiện tại đơn đi với động từ thêm -es: 'goes'."
                    },
                    new()
                    {
                        Order = 2,
                        Prompt = "They ___ breakfast at 7:00 AM on weekdays.",
                        OptionsJson = JsonSerializer.Serialize(new[] { "have", "has", "having", "had" }),
                        Answer = "have",
                        Explanation = "Chủ ngữ số nhiều 'They' ở thì hiện tại đơn đi với động từ nguyên mẫu 'have'."
                    },
                    new()
                    {
                        Order = 3,
                        Prompt = "Water ___ at 100 degrees Celsius under standard atmospheric pressure.",
                        OptionsJson = JsonSerializer.Serialize(new[] { "boils", "boil", "is boiling", "boiled" }),
                        Answer = "boils",
                        Explanation = "Diễn tả chân lý khoa học / sự thật hiển nhiên, dùng hiện tại đơn với danh từ không đếm được 'Water' -> 'boils'."
                    }
                ]
            },

            // Topic 2 - A1
            new()
            {
                Title = "Hiện tại tiếp diễn (Present Continuous)",
                Cefr = "A1",
                Order = 2,
                Summary = "Diễn tả hành động đang diễn ra ngay tại thời điểm nói hoặc một kế hoạch đã định sẵn trong tương lai gần.",
                Explanation = "1. Cấu trúc:\n- Khẳng định: S + am/is/are + V-ing.\n- Phủ định: S + am/is/are + not + V-ing.\n- Nghi vấn: Am/Is/Are + S + V-ing?\n\n2. Dấu hiệu nhận biết: now, right now, at the moment, currently; hoặc các câu mệnh lệnh gây chú ý như Look!, Listen!, Be quiet!.\n\n3. Lưu ý: Không dùng thì tiếp diễn với các động từ chỉ nhận thức, cảm giác, sở hữu (stative verbs) như: know, believe, like, love, understand, belong.",
                Examples = "- Look! The children are playing soccer in the park. (Nhìn kìa! Lũ trẻ đang đá bóng trong công viên.)\n- I am reading a fascinating grammar guide right now. (Tôi đang đọc một cẩm nang ngữ pháp hấp dẫn ngay lúc này.)\n- We are meeting our professor at 3 PM today. (Chúng tôi sẽ gặp giáo sư lúc 3 giờ chiều nay.)",
                Questions =
                [
                    new()
                    {
                        Order = 1,
                        Prompt = "Look! The cat ___ up the tall apple tree.",
                        OptionsJson = JsonSerializer.Serialize(new[] { "is climbing", "climbs", "climbed", "climb" }),
                        Answer = "is climbing",
                        Explanation = "Câu có mệnh lệnh gây chú ý 'Look!' diễn tả hành động đang diễn ra tại thời điểm nói -> 'is climbing'."
                    },
                    new()
                    {
                        Order = 2,
                        Prompt = "We ___ for our bus at the central terminal at the moment.",
                        OptionsJson = JsonSerializer.Serialize(new[] { "are waiting", "wait", "waits", "waiting" }),
                        Answer = "are waiting",
                        Explanation = "Dấu hiệu 'at the moment' đi với chủ ngữ 'We' -> dùng 'are waiting'."
                    },
                    new()
                    {
                        Order = 3,
                        Prompt = "Be quiet! The baby ___ peacefully in the bedroom.",
                        OptionsJson = JsonSerializer.Serialize(new[] { "is sleeping", "sleeps", "slept", "sleep" }),
                        Answer = "is sleeping",
                        Explanation = "Mệnh lệnh 'Be quiet!' báo hiệu hành động đang diễn ra -> dùng 'is sleeping'."
                    }
                ]
            },

            // Topic 3 - A2
            new()
            {
                Title = "Quá khứ đơn (Past Simple)",
                Cefr = "A2",
                Order = 3,
                Summary = "Diễn tả hành động hoặc sự việc đã xảy ra và chấm dứt hoàn toàn tại một thời điểm xác định trong quá khứ.",
                Explanation = "1. Cấu trúc:\n- Khẳng định: S + V2/ed (động từ có quy tắc thêm -ed; bất quy tắc dùng cột 2 như go -> went, see -> saw).\n- Phủ định: S + did not (didn't) + V_inf.\n- Nghi vấn: Did + S + V_inf?\n\n2. Dấu hiệu nhận biết: yesterday, last night, last week, last month, two days ago, in 2021, when I was young.",
                Examples = "- They visited Da Nang and Hoi An last summer vacation. (Họ đã đi thăm Đà Nẵng và Hội An vào kỳ nghỉ hè năm ngoái.)\n- He bought a brand new laptop two days ago. (Anh ấy đã mua một chiếc máy tính xách tay mới tinh cách đây hai ngày.)\n- Did you see the final match yesterday? (Bạn có xem trận chung kết ngày hôm qua không?)",
                Questions =
                [
                    new()
                    {
                        Order = 1,
                        Prompt = "Last weekend, our class ___ to the national history museum.",
                        OptionsJson = JsonSerializer.Serialize(new[] { "went", "go", "goes", "gone" }),
                        Answer = "went",
                        Explanation = "'Last weekend' là dấu hiệu quá khứ đơn; dạng quá khứ của động từ bất quy tắc 'go' là 'went'."
                    },
                    new()
                    {
                        Order = 2,
                        Prompt = "She ___ the important email yesterday because her internet was down.",
                        OptionsJson = JsonSerializer.Serialize(new[] { "did not send", "not sent", "does not send", "did not sent" }),
                        Answer = "did not send",
                        Explanation = "Câu phủ định quá khứ đơn dùng trợ động từ 'did not' cộng với động từ nguyên mẫu: 'did not send'."
                    },
                    new()
                    {
                        Order = 3,
                        Prompt = "The company ___ three new software engineers last month.",
                        OptionsJson = JsonSerializer.Serialize(new[] { "hired", "hires", "hiring", "hire" }),
                        Answer = "hired",
                        Explanation = "'Last month' xác định hành động xảy ra trong quá khứ -> dùng động từ thêm -ed 'hired'."
                    }
                ]
            },

            // Topic 4 - B1
            new()
            {
                Title = "Hiện tại hoàn thành (Present Perfect)",
                Cefr = "B1",
                Order = 4,
                Summary = "Diễn tả hành động xảy ra trong quá khứ và còn liên quan đến hiện tại, hành động vừa mới xảy ra, hoặc kinh nghiệm trải nghiệm.",
                Explanation = "1. Cấu trúc:\n- Khẳng định: S + have/has + V3/ed.\n- Phủ định: S + have/has + not + V3/ed.\n- Nghi vấn: Have/Has + S + V3/ed?\n\n2. Dấu hiệu nhận biết:\n- since + mốc thời gian (since 2018, since morning)\n- for + khoảng thời gian (for five years, for two hours)\n- already, yet, just, recently, ever, never, so far.",
                Examples = "- I have lived in this neighborhood for more than five years. (Tôi đã sống ở khu phố này hơn năm năm.)\n- Have you ever traveled overseas on your own? (Bạn đã bao giờ tự mình đi du lịch nước ngoài chưa?)\n- The engineering team has just deployed the updated system. (Đội ngũ kỹ thuật vừa triển khai hệ thống được cập nhật.)",
                Questions =
                [
                    new()
                    {
                        Order = 1,
                        Prompt = "Dr. Minh ___ at this medical research center since 2015.",
                        OptionsJson = JsonSerializer.Serialize(new[] { "has worked", "worked", "works", "is working" }),
                        Answer = "has worked",
                        Explanation = "'since 2015' chỉ hành động bắt đầu trong quá khứ kéo dài đến hiện tại -> dùng hiện tại hoàn thành 'has worked'."
                    },
                    new()
                    {
                        Order = 2,
                        Prompt = "Have you ___ eaten traditional pho in Hanoi?",
                        OptionsJson = JsonSerializer.Serialize(new[] { "ever", "never", "yet", "since" }),
                        Answer = "ever",
                        Explanation = "Trong câu hỏi trải nghiệm ở thì hiện tại hoàn thành, dùng 'ever' (đã từng bao giờ)."
                    },
                    new()
                    {
                        Order = 3,
                        Prompt = "They have not finalized the contract details ___.",
                        OptionsJson = JsonSerializer.Serialize(new[] { "yet", "already", "just", "since" }),
                        Answer = "yet",
                        Explanation = "'yet' (chưa) thường đứng ở cuối câu phủ định hoặc câu nghi vấn ở thì hiện tại hoàn thành."
                    }
                ]
            },

            // Topic 5 - B1
            new()
            {
                Title = "Câu điều kiện loại 1 & 2 (Conditionals)",
                Cefr = "B1",
                Order = 5,
                Summary = "Điều kiện loại 1 diễn tả sự việc có thể xảy ra ở hiện tại hoặc tương lai. Điều kiện loại 2 giả định điều trái ngược với thực tế ở hiện tại.",
                Explanation = "1. Câu điều kiện loại 1 (Real conditional):\n- Mệnh đề If: Hiện tại đơn (If + S + V(s/es))\n- Mệnh đề chính: Tương lai đơn (S + will/can/may + V_inf)\n- Ý nghĩa: Sự việc có khả năng cao sẽ xảy ra.\n\n2. Câu điều kiện loại 2 (Unreal conditional):\n- Mệnh đề If: Quá khứ đơn (If + S + V2/ed, to be dùng 'were' cho mọi ngôi)\n- Mệnh đề chính: S + would/could + V_inf\n- Ý nghĩa: Giả định một tình huống không có thật hoặc trái với thực tế ở hiện tại.",
                Examples = "- If it rains this afternoon, we will postpone the outdoor tennis game. (Nếu chiều nay trời mưa, chúng tôi sẽ hoãn trận quần vợt ngoài trời.)\n- If I had more free time, I would learn how to play the piano. (Nếu tôi có nhiều thời gian rảnh hơn, tôi sẽ học chơi đàn dương cầm.)\n- If she studied more consistently, she would pass the exam with ease. (Nếu cô ấy học tập kiên trì hơn, cô ấy sẽ vượt qua kỳ thi dễ dàng.)",
                Questions =
                [
                    new()
                    {
                        Order = 1,
                        Prompt = "If we finish our project early, we ___ to the beach this weekend.",
                        OptionsJson = JsonSerializer.Serialize(new[] { "will go", "would go", "went", "had gone" }),
                        Answer = "will go",
                        Explanation = "Câu điều kiện loại 1: Mệnh đề if ở hiện tại đơn 'finish' -> mệnh đề chính dùng 'will + V_inf' ('will go')."
                    },
                    new()
                    {
                        Order = 2,
                        Prompt = "If I ___ in your position, I would accept that job offer immediately.",
                        OptionsJson = JsonSerializer.Serialize(new[] { "were", "am", "will be", "have been" }),
                        Answer = "were",
                        Explanation = "Câu điều kiện loại 2 giả định trái thực tế hiện tại, động từ 'to be' trong mệnh đề if trang trọng dùng 'were'."
                    },
                    new()
                    {
                        Order = 3,
                        Prompt = "She would travel around the world if she ___ enough money.",
                        OptionsJson = JsonSerializer.Serialize(new[] { "had", "has", "will have", "would have" }),
                        Answer = "had",
                        Explanation = "Mệnh đề chính dùng 'would travel' (loại 2) -> mệnh đề if dùng thì quá khứ đơn 'had'."
                    }
                ]
            },

            // Topic 6 - B1
            new()
            {
                Title = "Mệnh đề quan hệ (Relative Clauses)",
                Cefr = "B1",
                Order = 6,
                Summary = "Mệnh đề bổ nghĩa cho danh từ đứng trước, kết nối thông tin bằng các đại từ quan hệ who, whom, which, that, whose.",
                Explanation = "1. Các đại từ quan hệ:\n- Who: thay thế cho danh từ chỉ người làm chủ ngữ hoặc tân ngữ.\n- Whom: thay thế cho danh từ chỉ người làm tân ngữ (thường đi sau giới từ như with whom, to whom).\n- Which: thay thế cho danh từ chỉ đồ vật, động vật, sự việc.\n- That: có thể thay thế cho who hoặc which trong mệnh đề quan hệ xác định (defining relative clause).\n- Whose: chỉ mối quan hệ sở hữu cho cả người và vật (whose + noun).\n\n2. Mệnh đề quan hệ không xác định (Non-defining):\nCung cấp thông tin bổ sung, được ngăn cách bởi dấu phẩy, KHÔNG dùng 'that' và không được lược bỏ đại từ quan hệ.",
                Examples = "- The software engineer who built this application is very talented. (Kỹ sư phần mềm người xây dựng ứng dụng này rất tài năng.)\n- The proposal, which was submitted yesterday afternoon, received immediate approval. (Đề xuất mà đã được nộp chiều hôm qua đã nhận được phê duyệt ngay.)\n- Meet the student whose research won the prestigious national prize. (Hãy gặp học sinh có công trình nghiên cứu đã đoạt giải thưởng quốc gia danh giá.)",
                Questions =
                [
                    new()
                    {
                        Order = 1,
                        Prompt = "The teacher ___ guided us through the placement test was very supportive.",
                        OptionsJson = JsonSerializer.Serialize(new[] { "who", "which", "whose", "whom" }),
                        Answer = "who",
                        Explanation = "Đại từ quan hệ thay thế cho danh từ chỉ người 'The teacher' và làm chủ ngữ cho mệnh đề quan hệ -> dùng 'who'."
                    },
                    new()
                    {
                        Order = 2,
                        Prompt = "This is the computer program ___ generates automated flashcard schedules.",
                        OptionsJson = JsonSerializer.Serialize(new[] { "which", "who", "whom", "whose" }),
                        Answer = "which",
                        Explanation = "Đại từ quan hệ thay thế cho danh từ chỉ sự vật 'the computer program' -> dùng 'which'."
                    },
                    new()
                    {
                        Order = 3,
                        Prompt = "I spoke with an author ___ book on linguistics became a bestseller.",
                        OptionsJson = JsonSerializer.Serialize(new[] { "whose", "who", "whom", "that" }),
                        Answer = "whose",
                        Explanation = "Chỉ quan hệ sở hữu đối với danh từ 'book' (cuốn sách của tác giả đó) -> dùng 'whose'."
                    }
                ]
            },

            // Topic 7 - B2
            new()
            {
                Title = "Câu bị động (Passive Voice)",
                Cefr = "B2",
                Order = 7,
                Summary = "Nhấn mạnh vào đối tượng chịu tác động của hành động thay vì người hoặc vật thực hiện hành động.",
                Explanation = "1. Cấu trúc tổng quát: S + be + V3/ed (+ by O).\n\n2. Biến đổi theo thì:\n- Hiện tại đơn: am/is/are + V3/ed\n- Quá khứ đơn: was/were + V3/ed\n- Hiện tại hoàn thành: have/has been + V3/ed\n- Tương lai đơn: will be + V3/ed\n- Động từ khuyết thiếu: modal + be + V3/ed\n\n3. Thường dùng trong văn phong học thuật, kỹ thuật, báo chí khi người thực hiện hành động không quan trọng, đã rõ ràng, hoặc muốn diễn đạt khách quan.",
                Examples = "- The official agreement was signed by both representatives yesterday. (Thỏa thuận chính thức đã được ký bởi cả hai đại diện vào hôm qua.)\n- English is widely spoken in international business conferences. (Tiếng Anh được sử dụng rộng rãi trong các hội nghị kinh doanh quốc tế.)\n- All safety measures must be strictly followed in the laboratory. (Mọi biện pháp an toàn phải được tuân thủ nghiêm ngặt trong phòng thí nghiệm.)",
                Questions =
                [
                    new()
                    {
                        Order = 1,
                        Prompt = "The annual financial report ___ by the board of directors yesterday.",
                        OptionsJson = JsonSerializer.Serialize(new[] { "was approved", "approved", "is approved", "has approved" }),
                        Answer = "was approved",
                        Explanation = "'yesterday' chỉ quá khứ và chủ ngữ 'report' là vật chịu tác động -> dùng câu bị động quá khứ đơn 'was approved'."
                    },
                    new()
                    {
                        Order = 2,
                        Prompt = "Thousands of active users ___ by the customer care department every week.",
                        OptionsJson = JsonSerializer.Serialize(new[] { "are supported", "is supported", "support", "supported" }),
                        Answer = "are supported",
                        Explanation = "'every week' là hiện tại đơn, chủ ngữ số nhiều 'Thousands of active users' chịu tác động -> dùng 'are supported'."
                    },
                    new()
                    {
                        Order = 3,
                        Prompt = "The comprehensive software update ___ by the engineering team by midnight.",
                        OptionsJson = JsonSerializer.Serialize(new[] { "will be completed", "will complete", "is completing", "completes" }),
                        Answer = "will be completed",
                        Explanation = "Diễn tả hành động sẽ được hoàn thành trong tương lai ở dạng bị động -> 'will be completed'."
                    }
                ]
            },

            // Topic 8 - B2
            new()
            {
                Title = "Động từ khuyết thiếu suy đoán & nghĩa vụ (Modal Verbs)",
                Cefr = "B2",
                Order = 8,
                Summary = "Diễn đạt mức độ chắc chắn, phỏng đoán sự việc ở hiện tại và quá khứ, cùng các sắc thái nghĩa vụ và khuyên nhủ.",
                Explanation = "1. Phỏng đoán ở hiện tại:\n- Must + V_inf: Chắc chắn đúng (có chứng cứ rõ ràng).\n- Can't + V_inf: Chắc chắn không thể xảy ra.\n- May / Might / Could + V_inf: Có thể xảy ra (không chắc chắn).\n\n2. Phỏng đoán trong quá khứ:\n- Must have + V3: Chắc hẳn là đã xảy ra (It must have rained last night; the ground is wet).\n- Can't have + V3: Chắc chắn đã không thể xảy ra.\n- Should have + V3: Lẽ ra nên làm gì trong quá khứ (nhưng thực tế đã không làm).",
                Examples = "- Her lights are on and music is playing; she must be at home. (Đèn phòng sáng và nhạc đang bật; cô ấy chắc hẳn đang ở nhà.)\n- You should have notified the team earlier about the rescheduled meeting. (Lẽ ra bạn nên thông báo cho nhóm sớm hơn về việc dời lịch họp.)\n- He can't have forgotten the presentation because I reminded him this morning. (Anh ấy không thể nào quên buổi thuyết trình vì sáng nay tôi vừa nhắc anh ấy.)",
                Questions =
                [
                    new()
                    {
                        Order = 1,
                        Prompt = "The office lights are completely off and the door is locked; everyone ___ left.",
                        OptionsJson = JsonSerializer.Serialize(new[] { "must have", "should have", "can't have", "might not" }),
                        Answer = "must have",
                        Explanation = "Dựa vào chứng cứ rõ ràng (đèn tắt và cửa khóa), suy đoán chắc chắn về hành động đã xảy ra trong quá khứ -> 'must have left'."
                    },
                    new()
                    {
                        Order = 2,
                        Prompt = "You ___ attended the orientation session; valuable study guidelines were shared.",
                        OptionsJson = JsonSerializer.Serialize(new[] { "should have", "must have", "can't have", "would" }),
                        Answer = "should have",
                        Explanation = "Diễn tả một sự tiếc nuối hoặc lời khuyên về việc lẽ ra nên làm trong quá khứ -> 'should have attended'."
                    },
                    new()
                    {
                        Order = 3,
                        Prompt = "Lan ___ arrived in London already; her flight took off only two hours ago.",
                        OptionsJson = JsonSerializer.Serialize(new[] { "can't have", "must have", "should have", "could" }),
                        Answer = "can't have",
                        Explanation = "Chuyến bay mới cất cánh 2 giờ trước nên chắc chắn không thể nào đã đến London -> dùng 'can't have arrived'."
                    }
                ]
            }
        };

        db.GrammarTopics.AddRange(topics);
        await db.SaveChangesAsync();
    }
}
