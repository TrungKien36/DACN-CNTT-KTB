import { create } from "zustand";
import { User, UserStats } from "@/lib/types";
import { mockApiService } from "@/services/mock-api";
import { liveApiService } from "@/services/live-api";
import { clearAppQueryCache } from "@/lib/query-provider";

interface AuthState {
  user: User | null;
  token: string | null;
  demoMode: boolean;
  isLoading: boolean;
  error: string | null;

  setDemoMode: (enabled: boolean) => void;
  setUser: (user: User | null) => void;
  syncStats: (stats: UserStats) => void;
  hydrateMe: () => Promise<User | null>;
  loginDemo: (role?: "student" | "admin") => Promise<void>;
  loginLive: (email: string, pass: string) => Promise<void>;
  registerLive: (name: string, email: string, pass: string) => Promise<void>;
  logout: () => Promise<void>;
  clearError: () => void;
}

export const useAuthStore = create<AuthState>((set, get) => ({
  // Default to live/anonymous mode: explicit opt-in required for demo mode
  user: null,
  token: null,
  demoMode: false,
  isLoading: false,
  error: null,

  setDemoMode: (enabled: boolean) => {
    clearAppQueryCache();
    if (enabled) {
      set({ demoMode: true, error: null });
      get().loginDemo("student");
    } else {
      if (typeof window !== "undefined") {
        sessionStorage.removeItem("accessToken");
      }
      set({ demoMode: false, user: null, token: null, error: null });
    }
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

  hydrateMe: async () => {
    try {
      if (get().demoMode) {
        const me = await mockApiService.getMe();
        set({ user: me });
        return me;
      }
      const me = await liveApiService.getMe();
      set({ user: me });
      return me;
    } catch {
      return null;
    }
  },

  loginDemo: async (role: "student" | "admin" = "student") => {
    clearAppQueryCache();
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
    clearAppQueryCache();
    set({ isLoading: true, error: null });
    try {
      const res = await liveApiService.login(email, pass);
      if (typeof window !== "undefined" && res.accessToken) {
        sessionStorage.setItem("accessToken", res.accessToken);
      }
      // Hydrate full user details and stats from GET /me
      let fullUser = res.user;
      try {
        const me = await liveApiService.getMe();
        if (me) fullUser = me;
      } catch {
        // Fall back to brief user if /me fails
      }
      set({
        user: fullUser,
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

  registerLive: async (name: string, email: string, pass: string) => {
    clearAppQueryCache();
    set({ isLoading: true, error: null });
    try {
      const res = await liveApiService.register(name, email, pass);
      if (typeof window !== "undefined" && res.accessToken) {
        sessionStorage.setItem("accessToken", res.accessToken);
      }
      let fullUser = res.user;
      try {
        const me = await liveApiService.getMe();
        if (me) fullUser = me;
      } catch {
        // Fall back to brief user
      }
      set({
        user: fullUser,
        token: res.accessToken,
        demoMode: false,
        isLoading: false,
      });
    } catch (err: any) {
      const message =
        err?.error?.message ||
        err?.message ||
        "Đăng ký thất bại. Vui lòng kiểm tra lại thông tin.";
      set({
        error: message,
        isLoading: false,
      });
      throw err;
    }
  },

  logout: async () => {
    clearAppQueryCache();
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
      if (typeof window !== "undefined") {
        sessionStorage.removeItem("accessToken");
      }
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
