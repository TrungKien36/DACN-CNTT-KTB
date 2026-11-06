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

export type QuestionType =
  | "mcq"
  | "fill"
  | "order"
  | "matching"
  | "listening"
  | "scramble";

export interface Question {
  id: string;
  type: QuestionType;
  prompt: string;
  options?: string[];
  tokens?: string[];
  pairs?: Record<string, string> | { left: string; right: string }[];
  audioText?: string;
  level?: number;
  lessonId?: string | null;
  answer?: string | Record<string, string>;
  explanation?: string;
  placement?: boolean;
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
  unlockedLessonId?: string | null;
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
  disclaimer?: string;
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
  currentUserRank?: number | null;
}

export interface ReviewCompleteResponse {
  heartsRestored: number;
  stats: UserStats;
}

export interface Correction {
  original: string;
  suggestion: string;
  reason: string;
}

export type WritingFeedbackItem = Correction;

export interface WritingEvaluation {
  mode: "mock" | "live";
  cefr: string;
  estimatedBand: number | null;
  scores: {
    grammar: number;
    vocabulary: number;
    coherence: number | null;
  };
  feedback: Correction[];
  rewrite: string;
  disclaimer?: string;
}

export interface SpeakingEvaluation {
  mode: "mock" | "live";
  transcript: string | null;
  cefr: string;
  estimatedBand?: number | null;
  scores: {
    grammar: number;
    vocabulary: number;
    coherence?: number | null;
    fluency: number | null;
    pronunciation: number | null;
  };
  feedback: Correction[];
  rewrite?: string;
  disclaimer?: string;
}

export interface AdminStats {
  users: number;
  courses: number;
  questions: number;
  completedLessons: number;
}

export interface ApiError {
  error: {
    code: string;
    message: string;
  };
}
