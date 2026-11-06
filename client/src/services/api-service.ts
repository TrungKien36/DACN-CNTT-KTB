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
  LeaderboardResponse,
  ReviewCompleteResponse,
  WritingEvaluation,
  SpeakingEvaluation,
  AdminStats,
  User,
} from "@/lib/types";

export interface IApiService {
  // Auth
  register(name: string, email: string, password: string): Promise<AuthResponse>;
  login(email: string, password: string): Promise<AuthResponse>;
  logout(): Promise<void>;
  getMe(): Promise<User>;

  // Courses & Lessons
  getCourses(): Promise<{ courses: Course[] }>;
  getCourse(id: string): Promise<CourseDetail>;
  getLesson(id: string): Promise<LessonDetail>;
  submitAnswer(lessonId: string, payload: LessonAnswerPayload): Promise<LessonAnswerResponse>;
  completeLesson(lessonId: string): Promise<LessonCompleteResponse>;

  // Adaptive Placement Test (CAT)
  startPlacement(): Promise<PlacementStartResponse>;
  submitPlacementAnswer(
    sessionId: string,
    questionId: string,
    answer: string
  ): Promise<PlacementAnswerResponse>;

  // Gamification
  getLeaderboard(period?: string): Promise<LeaderboardResponse>;
  completeReview(lessonId: string): Promise<ReviewCompleteResponse>;

  // AI Coach
  evaluateWriting(text: string, exam: "general" | "ielts" | "toeic"): Promise<WritingEvaluation>;
  evaluateSpeaking(
    payload: { audioBlob?: Blob; text?: string; exam: "general" | "ielts" | "toeic" }
  ): Promise<SpeakingEvaluation>;

  // Admin (requires admin role; verified by server)
  getAdminStats(): Promise<AdminStats>;
  getAdminCourses(): Promise<Course[]>;
  getAdminQuestions(): Promise<any[]>;
  createCourse(course: Partial<Course>): Promise<Course>;
  updateCourse(id: string, course: Partial<Course>): Promise<Course>;
  deleteCourse(id: string): Promise<void>;
  createQuestion(question: any): Promise<any>;
  updateQuestion(id: string, question: any): Promise<any>;
  deleteQuestion(id: string): Promise<void>;
}
