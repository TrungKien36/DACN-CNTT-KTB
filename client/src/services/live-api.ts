import { apiClient } from "./api-client";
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
  LeaderboardResponse,
  ReviewCompleteResponse,
  WritingEvaluation,
  SpeakingEvaluation,
  AdminStats,
  User,
} from "@/lib/types";

export class LiveApiService implements IApiService {
  async register(name: string, email: string, password: string): Promise<AuthResponse> {
    const res = await apiClient.post<AuthResponse>("/auth/register", { name, email, password });
    if (res.data.accessToken && typeof window !== "undefined") {
      sessionStorage.setItem("accessToken", res.data.accessToken);
    }
    return res.data;
  }

  async login(email: string, password: string): Promise<AuthResponse> {
    const res = await apiClient.post<AuthResponse>("/auth/login", { email, password });
    if (res.data.accessToken && typeof window !== "undefined") {
      sessionStorage.setItem("accessToken", res.data.accessToken);
    }
    return res.data;
  }

  async logout(): Promise<void> {
    try {
      await apiClient.post("/auth/logout");
    } finally {
      if (typeof window !== "undefined") {
        sessionStorage.removeItem("accessToken");
      }
    }
  }

  async getMe(): Promise<User> {
    const res = await apiClient.get<User>("/me");
    return res.data;
  }

  async getCourses(): Promise<{ courses: Course[] }> {
    const res = await apiClient.get<{ courses: Course[] }>("/courses");
    return res.data;
  }

  async getCourse(id: string): Promise<CourseDetail> {
    const res = await apiClient.get<CourseDetail>(`/courses/${id}`);
    return res.data;
  }

  async getLesson(id: string): Promise<LessonDetail> {
    const res = await apiClient.get<LessonDetail>(`/lessons/${id}`);
    return res.data;
  }

  async submitAnswer(
    lessonId: string,
    payload: LessonAnswerPayload
  ): Promise<LessonAnswerResponse> {
    const res = await apiClient.post<LessonAnswerResponse>(
      `/lessons/${lessonId}/answers`,
      payload
    );
    return res.data;
  }

  async completeLesson(lessonId: string): Promise<LessonCompleteResponse> {
    const res = await apiClient.post<LessonCompleteResponse>(
      `/lessons/${lessonId}/complete`
    );
    return res.data;
  }

  async startPlacement(): Promise<PlacementStartResponse> {
    const res = await apiClient.post<PlacementStartResponse>("/placement");
    return res.data;
  }

  async submitPlacementAnswer(
    sessionId: string,
    questionId: string,
    answer: string
  ): Promise<PlacementAnswerResponse> {
    const res = await apiClient.post<PlacementAnswerResponse>(
      `/placement/${sessionId}/answers`,
      { questionId, answer }
    );
    return res.data;
  }

  async getLeaderboard(period = "week"): Promise<LeaderboardResponse> {
    const res = await apiClient.get<LeaderboardResponse>("/leaderboard", {
      params: { period },
    });
    return res.data;
  }

  async completeReview(lessonId: string): Promise<ReviewCompleteResponse> {
    const res = await apiClient.post<ReviewCompleteResponse>("/review/complete", {
      lessonId,
    });
    return res.data;
  }

  async evaluateWriting(
    text: string,
    exam: "general" | "ielts" | "toeic"
  ): Promise<WritingEvaluation> {
    const res = await apiClient.post<WritingEvaluation>("/coach/writing", {
      text,
      exam,
    });
    return res.data;
  }

  async evaluateSpeaking(payload: {
    audioBlob?: Blob;
    text?: string;
    exam: "general" | "ielts" | "toeic";
  }): Promise<SpeakingEvaluation> {
    if (payload.audioBlob) {
      const formData = new FormData();
      formData.append("audio", payload.audioBlob, "recording.webm");
      formData.append("exam", payload.exam);
      const res = await apiClient.post<SpeakingEvaluation>("/coach/speaking", formData, {
        headers: { "Content-Type": "multipart/form-data" },
      });
      return res.data;
    } else {
      const res = await apiClient.post<SpeakingEvaluation>("/coach/speaking", {
        text: payload.text,
        exam: payload.exam,
      });
      return res.data;
    }
  }

  async getAdminStats(): Promise<AdminStats> {
    const res = await apiClient.get<AdminStats>("/admin/stats");
    return res.data;
  }

  async getAdminCourses(): Promise<Course[]> {
    const res = await apiClient.get<{ courses: Course[] }>("/admin/courses");
    return res.data.courses || [];
  }

  async getAdminQuestions(): Promise<any[]> {
    const res = await apiClient.get<{ questions: any[] }>("/admin/questions");
    return res.data.questions || [];
  }

  async createCourse(course: Partial<Course>): Promise<Course> {
    const res = await apiClient.post<Course>("/admin/courses", course);
    return res.data;
  }

  async updateCourse(id: string, course: Partial<Course>): Promise<Course> {
    const res = await apiClient.patch<Course>(`/admin/courses/${id}`, course);
    return res.data;
  }

  async deleteCourse(id: string): Promise<void> {
    await apiClient.delete(`/admin/courses/${id}`);
  }

  async createQuestion(question: any): Promise<any> {
    const res = await apiClient.post<any>("/admin/questions", question);
    return res.data;
  }

  async updateQuestion(id: string, question: any): Promise<any> {
    const res = await apiClient.patch<any>(`/admin/questions/${id}`, question);
    return res.data;
  }

  async deleteQuestion(id: string): Promise<void> {
    await apiClient.delete(`/admin/questions/${id}`);
  }
}

export const liveApiService = new LiveApiService();
