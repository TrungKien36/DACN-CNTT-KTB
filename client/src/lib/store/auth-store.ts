import { create } from "zustand";
import { User, UserStats } from "@/lib/types";
import { mockApiService } from "@/services/mock-api";
import { liveApiService } from "@/services/live-api";

interface AuthState {
  user: User | null;
  token: string | null;
  demoMode: boolean;
  isLoading: boolean;
  error: string | null;

  setDemoMode: (enabled: boolean) => void;
  setUser: (user: User | null) => void;
  syncStats: (stats: UserStats) => void;
  loginDemo: (role?: "student" | "admin") => Promise<void>;
  loginLive: (email: string, pass: string) => Promise<void>;
  logout: () => Promise<void>;
  clearError: () => void;
}

export const useAuthStore = create<AuthState>((set, get) => ({
  user: {
    id: "usr_demo_01",
    name: "Trần Anh Tuấn",
    email: "demo-student@ktb.edu.vn",
    role: "student",
    cefr: "B1",
    stats: {
      streak: 5,
      hearts: 5,
      maxHearts: 5,
      xp: 420,
      weeklyXp: 310,
      nextHeartAt: null,
    },
  },
  token: "demo_mock_token_12345",
  demoMode: true, // Default to demo so reviewers can immediately interact
  isLoading: false,
  error: null,

  setDemoMode: (enabled: boolean) => {
    set({ demoMode: enabled, error: null });
  },

  setUser: (user: User | null) => {
    set({ user });
  },

  syncStats: (stats: UserStats) => {
    const currentUser = get().user;
    if (currentUser) {
      set({
        user: {
          ...currentUser,
          stats: { ...stats },
        },
      });
    }
  },

  loginDemo: async (role: "student" | "admin" = "student") => {
    set({ isLoading: true, error: null });
    try {
      const email =
        role === "admin" ? "admin@ktb.edu.vn" : "student@ktb.edu.vn";
      const res = await mockApiService.login(email, "demo123");
      set({
        user: res.user,
        token: res.accessToken,
        demoMode: true,
        isLoading: false,
      });
    } catch (err: any) {
      set({
        error: err.message || "Đăng nhập demo thất bại",
        isLoading: false,
      });
    }
  },

  loginLive: async (email: string, pass: string) => {
    set({ isLoading: true, error: null });
    try {
      const res = await liveApiService.login(email, pass);
      set({
        user: res.user,
        token: res.accessToken,
        demoMode: false,
        isLoading: false,
      });
    } catch (err: any) {
      const message =
        err?.error?.message ||
        err?.message ||
        "Không thể kết nối đến máy chủ backend (http://localhost:4000/api)";
      set({
        error: message,
        isLoading: false,
      });
      throw err;
    }
  },

  logout: async () => {
    set({ isLoading: true });
    try {
      if (get().demoMode) {
        await mockApiService.logout();
      } else {
        await liveApiService.logout();
      }
    } catch {
      // ignore logout errors
    } finally {
      set({
        user: null,
        token: null,
        isLoading: false,
        error: null,
      });
    }
  },

  clearError: () => set({ error: null }),
}));
