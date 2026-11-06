export type UserRole = "student" | "admin";

export interface UserStats {
  streak: number;
  hearts: number;
  maxHearts: number;
  xp: number;
  weeklyXp: number;
  nextHeartAt?: string | null;
}

export interface User {
  id: string;
  name: string;
  email: string;
  role: UserRole;
  cefr?: string;
  stats?: UserStats;
}

export interface AuthResponse {
  user: User;
  accessToken: string;
}

export interface Course {
  id: string;
  title: string;
  track: "general" | "toeic" | "ielts";
  cefr: string;
  description: string;
  lessonCount: number;
  completedCount: number;
}

export interface Lesson {
  id: string;
  title: string;
  order: number;
  type: string;
  locked: boolean;
  completed: boolean;
}

export interface CourseDetail {
  course: Course;
  lessons: Lesson[];
}

export type QuestionType = "mcq" | "matching" | "scramble" | "listening";

export interface Question {
  id: string;
  type: QuestionType;
  prompt: string;
  options?: string[];
  tokens?: string[];
  pairs?: { left: string; right: string }[];
  audioText?: string;
}

export interface LessonDetail {
  id: string;
  title: string;
  questions: Question[];
}

export interface LessonAnswerPayload {
  questionId: string;
  answer: string | string[] | Record<string, string>;
  attemptId: string;
}

export interface LessonAnswerResponse {
  correct: boolean;
  explanation: string;
  stats: UserStats;
}

export interface LessonCompleteResponse {
  completed: boolean;
  xpAwarded: number;
  unlockedLessonId?: string;
  stats: UserStats;
}

export interface PlacementQuestion {
  id: string;
  prompt: string;
  options: string[];
}

export interface PlacementHistoryItem {
  level: number;
  correct: boolean;
}

export interface PlacementResult {
  cefr: string;
  level: number;
  toeicEstimate: {
    min: number;
    max: number;
  };
  ieltsEstimate: {
    min: number;
    max: number;
  };
  recommendedTrack: "general" | "toeic" | "ielts";
  history: PlacementHistoryItem[];
}

export interface PlacementStartResponse {
  sessionId: string;
  total: number;
  index: number;
  question: PlacementQuestion;
  level: number;
}

export interface PlacementAnswerResponse {
  correct: boolean;
  index: number;
  total: number;
  level: number;
  nextQuestion?: PlacementQuestion;
  result?: PlacementResult;
}

export interface LeaderboardEntry {
  rank: number;
  userId: string;
  name: string;
  xp: number;
}

export interface LeaderboardResponse {
  weekStart: string;
  entries: LeaderboardEntry[];
  currentUserRank?: number;
}

export interface ReviewCompleteResponse {
  heartsRestored: number;
  stats: UserStats;
}

export interface WritingFeedbackItem {
  original: string;
  suggestion: string;
  reason: string;
}

export interface WritingEvaluation {
  mode: "mock" | "live";
  cefr: string;
  estimatedBand: string;
  scores: {
    grammar: number;
    vocabulary: number;
    coherence: number;
  };
  feedback: WritingFeedbackItem[];
  rewrite: string;
  disclaimer?: string;
}

export interface SpeakingEvaluation {
  mode: "mock" | "live";
  transcript: string;
  cefr: string;
  scores: {
    fluency: number;
    grammar: number;
    vocabulary: number;
    pronunciation: number | null;
  };
  feedback: string;
  disclaimer?: string;
}

export interface AdminStats {
  totalUsers: number;
  totalQuestions: number;
  totalLessons: number;
  activeToday: number;
}

export interface ApiError {
  error: {
    code: string;
    message: string;
  };
}
