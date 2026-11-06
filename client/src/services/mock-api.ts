import { IApiService } from "./api-service";
import {
  AuthResponse,
  Course,
  CourseDetail,
  LessonDetail,
  LessonAnswerPayload,
  LessonAnswerResponse,
  LessonCompleteResponse,
  PlacementStartResponse,
  PlacementAnswerResponse,
  PlacementResult,
  LeaderboardResponse,
  ReviewCompleteResponse,
  WritingEvaluation,
  SpeakingEvaluation,
  AdminStats,
  User,
  Question,
} from "@/lib/types";

// State persistence for the mock session
let mockStats = {
  streak: 5,
  hearts: 5,
  maxHearts: 5,
  xp: 420,
  weeklyXp: 310,
  nextHeartAt: null as string | null,
};

let lastReviewTimestamp: number | null = null;
const completedLessonIds = new Set<string>(["lesson_gen_1", "lesson_gen_2"]);
type AnswerReceipt = { lessonId: string; questionId: string; correct: boolean; explanation: string; sequence: number };
const answerReceipts = new Map<string, AnswerReceipt>();
let answerSequence = 0;
let lastRewardSequence = 0;
const lessonCompletionSequence = new Map<string, number>();
function mockError(status: number, code: string, message: string): never {
  throw Object.assign(new Error(message), { error: { code, message }, response: { status, data: { error: { code, message } } } });
}
function hasCorrectAnswers(lessonId: string, after: number) {
  const lesson = mockLessonsData[lessonId];
  return !!lesson?.questions.length && lesson.questions.every(q =>
    [...answerReceipts.values()].some(a => a.lessonId === lessonId && a.questionId === q.id && a.correct && a.sequence > after));
}

let mockCurrentUser: User = {
  id: "usr_demo_01",
  name: "Trần Anh Tuấn",
  email: "demo-student@ktb.edu.vn",
  role: "student",
  cefr: "B1",
  stats: { ...mockStats },
};

// Adaptive Placement Question Bank (Level 1..6, 4 questions each to support any 12-question CAT path)
const placementQuestionBank: Record<
  number,
  Array<{ id: string; prompt: string; options: string[]; answer: string; level: number }>
> = {
  1: [
    {
      id: "pq_1_1",
      prompt: "She _____ from Vietnam. She is a student.",
      options: ["comes", "coming", "come", "are"],
      answer: "comes",
      level: 1,
    },
    {
      id: "pq_1_2",
      prompt: "Yesterday, I _____ a movie with my family.",
      options: ["watched", "watch", "watching", "watches"],
      answer: "watched",
      level: 1,
    },
    {
      id: "pq_1_3",
      prompt: "They _____ usually have breakfast at seven o'clock.",
      options: ["do", "does", "are", "have"],
      answer: "do",
      level: 1,
    },
    {
      id: "pq_1_4",
      prompt: "My brother is _____ engineer at a software company.",
      options: ["an", "a", "the", "one"],
      answer: "an",
      level: 1,
    },
  ],
  2: [
    {
      id: "pq_2_1",
      prompt: "If it rains tomorrow, we _____ the picnic.",
      options: ["will cancel", "canceled", "have canceled", "are canceling"],
      answer: "will cancel",
      level: 2,
    },
    {
      id: "pq_2_2",
      prompt: "He has lived in Da Nang _____ five years.",
      options: ["for", "since", "during", "while"],
      answer: "for",
      level: 2,
    },
    {
      id: "pq_2_3",
      prompt: "You _____ wear a helmet when riding a motorbike in Vietnam.",
      options: ["must", "can", "might", "may"],
      answer: "must",
      level: 2,
    },
    {
      id: "pq_2_4",
      prompt: "This laptop is much _____ than the one I bought last year.",
      options: ["faster", "more fast", "fastest", "fast"],
      answer: "faster",
      level: 2,
    },
  ],
  3: [
    {
      id: "pq_3_1",
      prompt: "By the time the manager arrived, the team _____ the report.",
      options: [
        "had already finished",
        "has finished",
        "was finishing",
        "would finish",
      ],
      answer: "had already finished",
      level: 3,
    },
    {
      id: "pq_3_2",
      prompt: "The new marketing strategy focuses _____ expanding into Asian markets.",
      options: ["on", "in", "with", "to"],
      answer: "on",
      level: 3,
    },
    {
      id: "pq_3_3",
      prompt: "Although he had little experience, he _____ the challenge successfully.",
      options: ["managed", "succeeded", "overcame", "achieved"],
      answer: "overcame",
      level: 3,
    },
    {
      id: "pq_3_4",
      prompt: "The project was delayed _____ unexpected supply chain disruptions.",
      options: ["due to", "because", "despite", "in order to"],
      answer: "due to",
      level: 3,
    },
  ],
  4: [
    {
      id: "pq_4_1",
      prompt:
        "Despite _____ the required qualifications, she was not selected for the senior role.",
      options: ["possessing", "possess", "possessed", "to possess"],
      answer: "possessing",
      level: 4,
    },
    {
      id: "pq_4_2",
      prompt: "The quarterly revenue figures _____ higher than initially projected.",
      options: ["turned out to be", "came across as", "put up with", "stood by"],
      answer: "turned out to be",
      level: 4,
    },
    {
      id: "pq_4_3",
      prompt: "The company plans to _____ its redundant manufacturing facilities next quarter.",
      options: ["phase out", "call off", "give in", "look down on"],
      answer: "phase out",
      level: 4,
    },
    {
      id: "pq_4_4",
      prompt: "Not until the audit was concluded _____ the accounting discrepancies revealed.",
      options: ["were", "was", "did", "have been"],
      answer: "were",
      level: 4,
    },
  ],
  5: [
    {
      id: "pq_5_1",
      prompt:
        "Seldom _____ such an articulate rebuttal during an academic seminar.",
      options: [
        "had the committee heard",
        "the committee had heard",
        "heard the committee",
        "did hear the committee",
      ],
      answer: "had the committee heard",
      level: 5,
    },
    {
      id: "pq_5_2",
      prompt:
        "The economic ramifications of the reform were so subtle as to be almost _____ to the casual observer.",
      options: ["imperceptible", "incomprehensible", "impeccable", "immutable"],
      answer: "imperceptible",
      level: 5,
    },
    {
      id: "pq_5_3",
      prompt: "The researcher's empirical findings _____ the prevailing hypothesis in developmental psychology.",
      options: ["corroborated", "obfuscated", "repudiated", "circumvented"],
      answer: "corroborated",
      level: 5,
    },
    {
      id: "pq_5_4",
      prompt: "Scarcely had the merger been announced _____ market regulators launched an antitrust probe.",
      options: ["when", "than", "then", "after"],
      answer: "when",
      level: 5,
    },
  ],
  6: [
    {
      id: "pq_6_1",
      prompt:
        "Had it not been for the board's swift intervention, the firm _____ liquidation proceedings.",
      options: [
        "would inevitably have faced",
        "will have faced",
        "must face",
        "could face formerly",
      ],
      answer: "would inevitably have faced",
      level: 6,
    },
    {
      id: "pq_6_2",
      prompt:
        "His speech was punctuated by subtle innuendos that effectively _____ his opponent's credibility.",
      options: ["undermined", "bolstered", "corroborated", "ameliorated"],
      answer: "undermined",
      level: 6,
    },
    {
      id: "pq_6_3",
      prompt: "The philosopher argued that moral obligations are _____ from subjective emotional preferences.",
      options: ["inextricable", "transient", "peripheral", "vacuous"],
      answer: "inextricable",
      level: 6,
    },
    {
      id: "pq_6_4",
      prompt: "The laureate delivered a keynote that held the delegates in _____ astonishment throughout the symposium.",
      options: ["rapt", "fleeting", "perfunctory", "tacit"],
      answer: "rapt",
      level: 6,
    },
  ],
};

// Adaptive placement state in session
interface PlacementSession {
  sessionId: string;
  currentIndex: number;
  total: number;
  currentLevel: number;
  history: Array<{ level: number; correct: boolean; questionId: string }>;
  usedQuestionIds: Set<string>;
}

let activePlacementSession: PlacementSession | null = null;

// Mock Courses matching canonical backend seed IDs: general, toeic, ielts
const mockCourses: Course[] = [
  {
    id: "general",
    title: "Tiếng Anh Giao Tiếp Thực Chiến",
    track: "general",
    cefr: "B1",
    description: "Nắm vững 1500+ từ vựng thông dụng và phản xạ tự nhiên trong giao tiếp đời sống hàng ngày.",
    lessonCount: 6,
    completedCount: 2,
  },
  {
    id: "toeic",
    title: "Chinh Phục TOEIC 750+ Cấp Tốc",
    track: "toeic",
    cefr: "B2",
    description: "Chiến thuật xử lý bẫy Part 5, 6, 7 và tăng tốc độ đọc hiểu văn bản thương mại.",
    lessonCount: 8,
    completedCount: 0,
  },
  {
    id: "ielts",
    title: "IELTS Academic Writing & Speaking",
    track: "ielts",
    cefr: "C1",
    description: "Phát triển tư duy phản biện, lập dàn ý Band 7.0+ và luyện ngữ điệu tự nhiên.",
    lessonCount: 10,
    completedCount: 0,
  },
];

// Mock Lessons for General Course
const mockLessonsData: Record<string, LessonDetail> = {
  "lesson_gen_1": {
    id: "lesson_gen_1",
    title: "Bài 1: Giao tiếp tại công sở & Chào hỏi chuyên nghiệp",
    questions: [
      {
        id: "q_mcq_1",
        type: "mcq",
        prompt: "Chọn câu trả lời lịch sự nhất khi gặp đối tác lần đầu tiên:",
        options: [
          "It is a pleasure to make your acquaintance.",
          "What is up with you today?",
          "Hey you, who are you?",
          "Nice day, give me your card.",
        ],
      },
      {
        id: "q_match_1",
        type: "matching",
        prompt: "Ghép từng cặp từ vựng công sở với nghĩa tiếng Việt tương ứng:",
        pairs: {
          "Colleague": "Đồng nghiệp",
          "Deadline": "Hạn chót",
          "Negotiate": "Đàm phán",
          "Promote": "Thăng chức",
        },
      },
      {
        id: "q_order_1",
        type: "order",
        prompt: "Sắp xếp các từ sau thành câu email đề nghị cuộc họp hoàn chỉnh:",
        tokens: ["Would", "you", "be", "available", "for", "a", "brief", "call?"],
      },
      {
        id: "q_fill_1",
        type: "fill",
        prompt: "We need to _____ the quarterly budget report before Friday.",
        options: ["finalize", "quarterly", "budget", "report"],
      },
      {
        id: "q_listen_1",
        type: "listening",
        prompt: "Nghe câu phát âm và gõ lại từ còn thiếu trong dấu ngoặc:",
        audioText: "We need to finalize the quarterly budget report before Friday.",
        options: ["finalize", "quarterly", "budget", "report"],
      },
    ],
  },
  "lesson_gen_2": {
    id: "lesson_gen_2",
    title: "Bài 2: Thuyết trình ý tưởng & Thảo luận nhóm",
    questions: [
      {
        id: "q_mcq_2",
        type: "mcq",
        prompt: "Cụm từ nào dùng để chuyển ý sang nội dung tiếp theo khi thuyết trình?",
        options: [
          "Moving on to our next key finding...",
          "Stop talking and look here...",
          "I will say another thing now...",
          "The end of everything is near...",
        ],
      },
      {
        id: "q_order_2",
        type: "order",
        prompt: "Sắp xếp các từ để nhấn mạnh lợi thế cạnh tranh:",
        tokens: ["Our", "core", "strength", "lies", "in", "continuous", "innovation."],
      },
    ],
  },
  "lesson_gen_3": {
    id: "lesson_gen_3",
    title: "Bài 3: Xử lý email khách hàng phàn nàn",
    questions: [
      {
        id: "q_match_2",
        type: "matching",
        prompt: "Ghép các cặp từ biểu đạt sự thấu hiểu khách hàng:",
        pairs: {
          "Inconvenience": "Sự bất tiện",
          "Apologize": "Xin lỗi chân thành",
          "Resolve": "Giải quyết sự cố",
          "Compensation": "Khoản đền bù",
        },
      },
    ],
  },
};

let mockAdminQuestions = [
  { id: "q_admin_1", track: "general", level: 3, cefr: "B1", prompt: "By the time the manager arrived...", type: "mcq", explanation: "Thì quá khứ hoàn thành diễn tả hành động trước.", answer: "had already finished" },
  { id: "q_admin_2", track: "toeic", level: 4, cefr: "B2", prompt: "Despite possessing the required...", type: "mcq", explanation: "Danh động từ sau giới từ Despite.", answer: "possessing" },
  { id: "q_admin_3", track: "ielts", level: 5, cefr: "C1", prompt: "Seldom had the committee heard...", type: "mcq", explanation: "Cấu trúc đảo ngữ với trạng từ phủ định Seldom.", answer: "had the committee heard" },
  { id: "q_admin_4", track: "general", level: 2, cefr: "A2", prompt: "He has lived in Da Nang for...", type: "mcq", explanation: "For + khoảng thời gian.", answer: "for" },
];

export class MockApiService implements IApiService {
  async register(name: string, email: string, _password: string): Promise<AuthResponse> {
    await new Promise((r) => setTimeout(r, 400));
    mockCurrentUser = {
      id: "usr_" + Math.random().toString(36).substring(2, 9),
      name,
      email,
      role: "student",
      cefr: "B1",
      stats: { ...mockStats },
    };
    return {
      user: mockCurrentUser,
      accessToken: "mock_jwt_access_token_" + Date.now(),
    };
  }

  async login(email: string, _password: string): Promise<AuthResponse> {
    await new Promise((r) => setTimeout(r, 400));
    const role = email.toLowerCase().includes("admin") ? "admin" : "student";
    mockCurrentUser = {
      id: role === "admin" ? "usr_admin_01" : "usr_demo_01",
      name: role === "admin" ? "Quản trị viên Hệ thống" : "Trần Anh Tuấn (Demo)",
      email,
      role,
      cefr: role === "admin" ? "C2" : "B1",
      stats: { ...mockStats },
    };
    return {
      user: mockCurrentUser,
      accessToken: "mock_jwt_access_token_" + Date.now(),
    };
  }

  async logout(): Promise<void> {
    await new Promise((r) => setTimeout(r, 200));
  }

  async getMe(): Promise<User> {
    await new Promise((r) => setTimeout(r, 250));
    return {
      ...mockCurrentUser,
      stats: { ...mockStats },
    };
  }

  async getCourses(): Promise<{ courses: Course[] }> {
    await new Promise((r) => setTimeout(r, 300));
    return {
      courses: mockCourses.map((c) => ({
        ...c,
        completedCount: c.id === "general" ? completedLessonIds.size : 0,
      })),
    };
  }

  async getCourse(id: string): Promise<CourseDetail> {
    await new Promise((r) => setTimeout(r, 300));
    const course = mockCourses.find((c) => c.id === id) || mockCourses[0];
    const isCompleted1 = completedLessonIds.has("lesson_gen_1");
    const isCompleted2 = completedLessonIds.has("lesson_gen_2");
    const isCompleted3 = completedLessonIds.has("lesson_gen_3");

    const lessons = [
      { id: "lesson_gen_1", title: "Bài 1: Giao tiếp tại công sở & Chào hỏi", order: 1, type: "micro", locked: false, completed: isCompleted1 },
      { id: "lesson_gen_2", title: "Bài 2: Thuyết trình ý tưởng & Thảo luận", order: 2, type: "micro", locked: !isCompleted1, completed: isCompleted2 },
      { id: "lesson_gen_3", title: "Bài 3: Xử lý email khách hàng phàn nàn", order: 3, type: "micro", locked: !isCompleted2, completed: isCompleted3 },
      { id: "lesson_gen_4", title: "Bài 4: Đàm phán giá cả và hợp đồng", order: 4, type: "micro", locked: !isCompleted3, completed: false },
      { id: "lesson_gen_5", title: "Bài 5: Báo cáo số liệu tài chính quý", order: 5, type: "micro", locked: true, completed: false },
      { id: "lesson_gen_6", title: "Bài 6: Tổng kết & Ôn luyện kỹ năng tổng thể", order: 6, type: "review", locked: true, completed: false },
    ];
    return { course, lessons };
  }

  async getLesson(id: string): Promise<LessonDetail> {
    await new Promise((r) => setTimeout(r, 350));
    const lesson = mockLessonsData[id] || mockLessonsData["lesson_gen_1"];
    return lesson;
  }

  async submitAnswer(
    lessonId: string,
    payload: LessonAnswerPayload
  ): Promise<LessonAnswerResponse> {
    await new Promise((r) => setTimeout(r, 300));

    // In backend server.js line 109-110:
    // If user has 0 hearts, answer is rejected with 409 HEARTS_EMPTY UNLESS this is a review session on a completed lesson!
    const isReview = completedLessonIds.has(lessonId);
    const question = mockLessonsData[lessonId]?.questions.find(q => q.id === payload.questionId);
    if (!question) mockError(400, "INVALID_QUESTION", "Câu hỏi không thuộc bài học.");
    const previous = answerReceipts.get(payload.attemptId);
    if (previous) {
      if (previous.lessonId !== lessonId || previous.questionId !== payload.questionId) mockError(409, "REQUEST_REUSED", "Mã lượt làm đã được dùng cho câu khác.");
      return { correct: previous.correct, explanation: previous.explanation, stats: { ...mockStats } };
    }
    if (mockStats.hearts <= 0 && !isReview) {
      const err = new Error("Hết tim! Vui lòng ôn tập để hồi tim trước khi tiếp tục bài học.");
      (err as any).response = {
        status: 409,
        data: {
          error: {
            code: "HEARTS_EMPTY",
            message: "Bạn đã hết tim. Hãy hoàn thành bài ôn tập trên bài đã học để nạp lại năng lượng!",
          },
        },
      };
      throw err;
    }

    let isCorrect = true;
    let explanation = "Xuất sắc! Câu trả lời hoàn toàn chính xác.";

    // Validate per question type
    if (payload.questionId === "q_mcq_1") {
      isCorrect = payload.answer === "It is a pleasure to make your acquaintance.";
      explanation = isCorrect
        ? "Chính xác! 'It is a pleasure to make your acquaintance' là cách chào trang trọng và lịch sự nhất trong môi trường kinh doanh."
        : "Chưa đúng. 'It is a pleasure to make your acquaintance' là mẫu câu chuẩn mực nhất khi gặp đối tác kinh doanh.";
    } else if (payload.questionId === "q_mcq_2") {
      isCorrect = payload.answer === "Moving on to our next key finding...";
      explanation = isCorrect ? "Rất chính xác!" : "Đáp án chưa đúng. Vui lòng thử lại.";
    } else if (payload.questionId === "q_order_1" || payload.questionId === "q_scramble_1") {
      const target = "Would you be available for a brief call?";
      const ansStr = Array.isArray(payload.answer) ? payload.answer.join(" ") : payload.answer;
      isCorrect = ansStr === target;
      explanation = isCorrect
        ? "Tuyệt vời! 'Would you be available for a brief call?' là lời mời họp qua điện thoại rất lịch sự."
        : `Chưa chính xác. Thứ tự chuẩn là: '${target}'`;
    } else if (payload.questionId === "q_order_2" || payload.questionId === "q_scramble_2") {
      const target = "Our core strength lies in continuous innovation.";
      const ansStr = Array.isArray(payload.answer) ? payload.answer.join(" ") : payload.answer;
      isCorrect = ansStr === target;
      explanation = isCorrect
        ? "Chính xác! Cấu trúc 'lies in' (nằm ở chỗ) kết hợp danh từ rất tự nhiên."
        : `Thứ tự đúng: '${target}'`;
    } else if (payload.questionId === "q_match_1" || payload.questionId === "q_match_2") {
      const expected = question!.pairs;
      const answer = payload.answer;
      isCorrect = !!expected && !Array.isArray(expected) && typeof answer === "object" && !Array.isArray(answer) &&
        JSON.stringify(Object.entries(expected).sort()) === JSON.stringify(Object.entries(answer).sort());
      explanation = isCorrect ? "Bạn đã ghép chính xác các cặp từ." : "Chưa đúng. Hãy kiểm tra lại các cặp từ.";
    } else if (payload.questionId === "q_fill_1") {
      const ans = String(payload.answer).trim().toLowerCase();
      isCorrect = ans === "finalize";
      explanation = isCorrect
        ? "Hoàn toàn chính xác! Động từ 'finalize' mang nghĩa hoàn tất, chốt lại văn bản."
        : "Chưa chính xác. Từ cần điền là 'finalize'.";
    } else if (payload.questionId === "q_listen_1") {
      const ans = String(payload.answer).trim().toLowerCase();
      isCorrect = ans === "finalize" || ans.includes("finalize");
      explanation = isCorrect
        ? "Rất tốt! Bạn đã nghe chuẩn từ khóa 'finalize' (hoàn tất/chốt lại)."
        : "Từ cần điền là 'finalize' (động từ: hoàn thiện, chốt lại).";
    }

    if (!isCorrect && !isReview) {
      mockStats.hearts = Math.max(0, mockStats.hearts - 1);
    }
    answerReceipts.set(payload.attemptId, { lessonId, questionId: payload.questionId, correct: isCorrect, explanation, sequence: ++answerSequence });

    return {
      correct: isCorrect,
      explanation,
      stats: { ...mockStats },
    };
  }

  // Idempotent lesson completion matching backend-core server.js lines 117-133:
  // If already completed: xpAwarded = 0, no XP farmed!
  // If first time: xpAwarded = 30, unlocks next lesson.
  async completeLesson(lessonId: string): Promise<LessonCompleteResponse> {
    await new Promise((r) => setTimeout(r, 400));

    let xpAwarded = 0;
    if (!completedLessonIds.has(lessonId)) {
      if (!hasCorrectAnswers(lessonId, 0)) mockError(409, "INCOMPLETE", "Hoàn thành đúng tất cả câu hỏi trước.");
      completedLessonIds.add(lessonId);
      lessonCompletionSequence.set(lessonId, answerSequence);
      xpAwarded = 30; // Backend awards 30 XP
      mockStats.xp += xpAwarded;
      mockStats.weeklyXp += xpAwarded;
    }

    // Determine next unlocked lesson
    let unlockedLessonId: string | null = null;
    if (lessonId === "lesson_gen_1") unlockedLessonId = "lesson_gen_2";
    else if (lessonId === "lesson_gen_2") unlockedLessonId = "lesson_gen_3";
    else if (lessonId === "lesson_gen_3") unlockedLessonId = "lesson_gen_4";

    return {
      completed: true,
      xpAwarded,
      unlockedLessonId,
      stats: { ...mockStats },
    };
  }

  // Review completion matching backend-core server.js lines 134-149:
  // Requires: completed lesson, 30-min cooldown, +1 heart, 0 XP awarded!
  async completeReview(lessonId: string): Promise<ReviewCompleteResponse> {
    await new Promise((r) => setTimeout(r, 400));

    if (!completedLessonIds.has(lessonId)) {
      const err = new Error("Chỉ có thể ôn tập bài học đã hoàn thành.");
      (err as any).response = {
        status: 403,
        data: { error: { code: "REVIEW_LOCKED", message: "Chỉ ôn tập bài đã hoàn thành." } },
      };
      throw err;
    }

    const now = Date.now();
    if (lastReviewTimestamp && now - lastReviewTimestamp < 1800000) {
      const err = new Error("Mỗi 30 phút chỉ nhận tim ôn tập một lần.");
      (err as any).response = {
        status: 429,
        data: { error: { code: "REVIEW_COOLDOWN", message: "Mỗi 30 phút chỉ nhận tim ôn tập một lần." } },
      };
      throw err;
    }

    if (mockStats.hearts >= 5) {
      const err = new Error("Bạn đã đủ tim (5/5).");
      (err as any).response = {
        status: 409,
        data: { error: { code: "HEARTS_FULL", message: "Bạn đã đủ tim." } },
      };
      throw err;
    }

    const boundary = Math.max(lastRewardSequence, lessonCompletionSequence.get(lessonId) ?? 0);
    if (!hasCorrectAnswers(lessonId, boundary)) mockError(409, "INCOMPLETE", "Trả lời đúng tất cả câu hỏi trong lượt ôn tập mới.");
    lastReviewTimestamp = now;
    lastRewardSequence = answerSequence;
    mockStats.hearts = Math.min(5, mockStats.hearts + 1);
    // Notice: NO XP awarded on review, matching real backend!

    return {
      heartsRestored: 1,
      stats: { ...mockStats },
    };
  }

  // Adaptive Placement Test (CAT)
  async startPlacement(): Promise<PlacementStartResponse> {
    await new Promise((r) => setTimeout(r, 350));
    const sessionId = "cat_session_" + Date.now();
    const initialLevel = 3; // Start at B1 = Level 3 according to API-CONTRACT
    const q = placementQuestionBank[initialLevel][0];

    activePlacementSession = {
      sessionId,
      currentIndex: 1,
      total: 12,
      currentLevel: initialLevel,
      history: [],
      usedQuestionIds: new Set([q.id]),
    };

    return {
      sessionId,
      total: 12,
      index: 1,
      question: {
        id: q.id,
        prompt: q.prompt,
        options: q.options,
      },
      level: initialLevel,
    };
  }

  async submitPlacementAnswer(
    sessionId: string,
    questionId: string,
    answer: string
  ): Promise<PlacementAnswerResponse> {
    await new Promise((r) => setTimeout(r, 300));
    if (!activePlacementSession || activePlacementSession.sessionId !== sessionId) {
      throw new Error("Phiên kiểm tra không hợp lệ hoặc đã hết hạn.");
    }

    const currentLevel = activePlacementSession.currentLevel;
    // Find question
    const qList = placementQuestionBank[currentLevel] || [];
    const q = qList.find((item) => item.id === questionId) || qList[0];

    const isCorrect = answer === q.answer;
    activePlacementSession.history.push({
      level: currentLevel,
      correct: isCorrect,
      questionId,
    });

    const nextIndex = activePlacementSession.currentIndex + 1;

    // CAT logic: +1 if correct, -1 if wrong, clamp between 1 and 6
    let nextLevel = isCorrect ? currentLevel + 1 : currentLevel - 1;
    nextLevel = Math.max(1, Math.min(6, nextLevel));
    activePlacementSession.currentLevel = nextLevel;

    if (nextIndex > activePlacementSession.total) {
      // Completed 12 questions! Calculate CEFR and estimates matching backend domain.js
      const clamp = (n: number) => Math.max(1, Math.min(6, n));
      const calcLevel = clamp(
        Math.round(
          activePlacementSession.history.reduce(
            (sum, a) => sum + a.level + (a.correct ? 0.5 : -0.5),
            0
          ) / activePlacementSession.history.length
        )
      );
      const toeic = [
        [10, 250],
        [255, 400],
        [405, 600],
        [605, 780],
        [785, 900],
        [905, 990],
      ][calcLevel - 1];
      const ielts = [
        [1, 2],
        [2.5, 3.5],
        [4, 5],
        [5.5, 6.5],
        [7, 8],
        [8.5, 9],
      ][calcLevel - 1];
      const CEFR_LIST = ["A1", "A2", "B1", "B2", "C1", "C2"];

      const result: PlacementResult = {
        level: calcLevel,
        cefr: CEFR_LIST[calcLevel - 1],
        toeicEstimate: { min: toeic[0], max: toeic[1] },
        ieltsEstimate: { min: ielts[0], max: ielts[1] },
        recommendedTrack: calcLevel >= 4 ? "ielts" : "general",
        history: activePlacementSession.history.map((h) => ({
          level: h.level,
          correct: h.correct,
        })),
        disclaimer: "Ước lượng học tập, không thay thế bài thi chứng chỉ chính thức.",
      };

      return {
        correct: isCorrect,
        index: activePlacementSession.currentIndex,
        total: 12,
        level: nextLevel,
        result,
      };
    }

    // Pick next question not yet used
    activePlacementSession.currentIndex = nextIndex;
    const candidates = placementQuestionBank[nextLevel] || placementQuestionBank[3];
    let nextQ = candidates.find((cand) => !activePlacementSession!.usedQuestionIds.has(cand.id));
    if (!nextQ) {
      nextQ = candidates[0];
    }
    activePlacementSession.usedQuestionIds.add(nextQ.id);

    return {
      correct: isCorrect,
      index: nextIndex,
      total: 12,
      level: nextLevel,
      nextQuestion: {
        id: nextQ.id,
        prompt: nextQ.prompt,
        options: nextQ.options,
      },
    };
  }

  async getLeaderboard(_period = "week"): Promise<LeaderboardResponse> {
    await new Promise((r) => setTimeout(r, 300));
    return {
      weekStart: new Date(Date.now() - 3 * 24 * 3600 * 1000).toISOString(),
      entries: [
        { rank: 1, userId: "u_top1", name: "Lê Minh Hoàng", xp: 1450 },
        { rank: 2, userId: "u_top2", name: "Nguyễn Thảo Vy", xp: 1280 },
        { rank: 3, userId: "u_top3", name: "Phạm Quốc Bảo", xp: 1120 },
        { rank: 4, userId: mockCurrentUser.id, name: mockCurrentUser.name, xp: mockStats.weeklyXp },
        { rank: 5, userId: "u_5", name: "Đặng Thuỳ Linh", xp: 290 },
        { rank: 6, userId: "u_6", name: "Vũ Hải Nam", xp: 240 },
        { rank: 7, userId: "u_7", name: "Hoàng Gia Huy", xp: 180 },
      ],
      currentUserRank: 4,
    };
  }

  async evaluateWriting(
    text: string,
    exam: "general" | "ielts" | "toeic"
  ): Promise<WritingEvaluation> {
    await new Promise((r) => setTimeout(r, 800));
    const wordCount = text.trim().split(/\s+/).length;

    let band = 6.5;
    let cefr = "B2";
    if (wordCount < 40) {
      band = 5.0;
      cefr = "B1";
    } else if (wordCount > 100) {
      band = 7.5;
      cefr = "C1";
    }

    return {
      mode: "mock",
      cefr,
      estimatedBand: band,
      scores: {
        grammar: 6.5,
        vocabulary: 6.0,
        coherence: 7.0,
      },
      feedback: [
        {
          original: "I think that technology is very good for learning.",
          suggestion: "In my perspective, technological advancements significantly enhance pedagogical efficiency.",
          reason: "Nâng cao tính học thuật bằng cách thay thế 'very good' bằng các danh từ và tính từ mang tính chuyên sâu.",
        },
        {
          original: "Because students can find many things online.",
          suggestion: "This is primarily because learners can access a vast repository of educational materials on digital platforms.",
          reason: "Tránh bắt đầu câu bằng liên từ đơn lẻ 'Because'; bổ sung danh từ ghép 'digital platforms'.",
        },
      ],
      rewrite:
        "In my perspective, technological advancements significantly enhance pedagogical efficiency. This is primarily because learners can access a vast repository of educational materials on digital platforms.",
      disclaimer: "Kết quả chấm từ mô hình AI Mock (Chế độ Demo). Để kích hoạt chấm điểm qua DeepSeek / GPT-4o-mini thực tế, hãy kết nối backend.",
    };
  }

  async evaluateSpeaking(payload: {
    audioBlob?: Blob;
    text?: string;
    exam: "general" | "ielts" | "toeic";
  }): Promise<SpeakingEvaluation> {
    await new Promise((r) => setTimeout(r, 900));

    // Contract requirement: Text-only speaking must return pronunciation: null, fluency: null
    if (!payload.audioBlob && payload.text) {
      return {
        mode: "mock",
        transcript: payload.text,
        cefr: "B2",
        estimatedBand: null,
        scores: {
          grammar: 6.5,
          vocabulary: 7.0,
          coherence: 6.5,
          fluency: null,
          pronunciation: null,
        },
        feedback: [
          {
            original: payload.text.slice(0, 50),
            suggestion: "Luyện tập nối âm và ngắt nghỉ tự nhiên theo cụm nghĩa.",
            reason: "Chế độ văn bản thuần túy không đo được ngữ điệu hoặc phát âm từ âm thanh thực tế.",
          },
        ],
        disclaimer: "Điểm phát âm và độ trôi chảy là null vì bạn nhập văn bản thay vì thu âm bằng giọng nói.",
      };
    }

    // Audio mode: Never fabricate transcript or pronunciation from demo audio!
    return {
      mode: "mock",
      transcript: null,
      cefr: "B1",
      estimatedBand: null,
      scores: {
        grammar: 6.0,
        vocabulary: 6.0,
        coherence: null,
        fluency: null,
        pronunciation: null,
      },
      feedback: [
        {
          original: "",
          suggestion: "Kết nối dịch vụ backend với OpenAI Whisper để chuyển hóa âm thanh và nhận diện giọng nói thực tế.",
          reason: "Chế độ Demo không giả mạo văn bản nhận diện (transcript) hoặc điểm phát âm khi không có API Whisper.",
        },
      ],
      disclaimer: "Dữ liệu Demo: Không tự tạo transcript hoặc điểm phát âm khi chạy không có backend AI.",
    };
  }

  async getAdminStats(): Promise<AdminStats> {
    await new Promise((r) => setTimeout(r, 200));
    return {
      users: 1248,
      courses: mockCourses.length,
      questions: mockAdminQuestions.length,
      completedLessons: 48,
    };
  }

  async getAdminCourses(): Promise<Course[]> {
    await new Promise((r) => setTimeout(r, 250));
    return [...mockCourses];
  }

  async getAdminQuestions(): Promise<any[]> {
    await new Promise((r) => setTimeout(r, 250));
    return [...mockAdminQuestions];
  }

  async createCourse(course: Partial<Course>): Promise<Course> {
    await new Promise((r) => setTimeout(r, 300));
    const newCourse: Course = {
      id: "course_" + Date.now(),
      title: course.title || "Khóa học mới",
      track: course.track || "general",
      cefr: course.cefr || "B1",
      description: course.description || "Mô tả khóa học",
      lessonCount: 5,
      completedCount: 0,
    };
    mockCourses.push(newCourse);
    return newCourse;
  }

  async updateCourse(id: string, course: Partial<Course>): Promise<Course> {
    await new Promise((r) => setTimeout(r, 300));
    const idx = mockCourses.findIndex((c) => c.id === id);
    if (idx === -1) throw new Error("Khóa học không tồn tại.");
    mockCourses[idx] = { ...mockCourses[idx], ...course };
    return mockCourses[idx];
  }

  async deleteCourse(id: string): Promise<void> {
    await new Promise((r) => setTimeout(r, 300));
    const idx = mockCourses.findIndex((c) => c.id === id);
    if (idx !== -1) mockCourses.splice(idx, 1);
  }

  async createQuestion(question: any): Promise<any> {
    await new Promise((r) => setTimeout(r, 300));
    const newQ = {
      id: "q_" + Date.now(),
      ...question,
    };
    mockAdminQuestions.push(newQ);
    return newQ;
  }

  async updateQuestion(id: string, question: any): Promise<any> {
    await new Promise((r) => setTimeout(r, 300));
    const idx = mockAdminQuestions.findIndex((q) => q.id === id);
    if (idx === -1) throw new Error("Câu hỏi không tồn tại.");
    mockAdminQuestions[idx] = { ...mockAdminQuestions[idx], ...question };
    return mockAdminQuestions[idx];
  }

  async deleteQuestion(id: string): Promise<void> {
    await new Promise((r) => setTimeout(r, 300));
    const idx = mockAdminQuestions.findIndex((q) => q.id === id);
    if (idx !== -1) mockAdminQuestions.splice(idx, 1);
  }
}

export const mockApiService = new MockApiService();
