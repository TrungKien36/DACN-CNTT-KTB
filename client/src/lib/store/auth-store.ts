import { create } from "zustand";
import { User, UserStats } from "@/lib/types";
import { mockApiService } from "@/services/mock-api";
import { liveApiService } from "@/services/live-api";
import { attemptTokenRefresh } from "@/services/api-client";
import { beginSession, commitAccessToken, isCurrentSession, onSessionChange, sessionGeneration } from "@/services/auth-session";
import { clearAppQueryCache } from "@/lib/query-provider";

interface AuthState {
  user: User | null;
  token: string | null;
  demoMode: boolean;
  isLoading: boolean;
  isHydrating: boolean;
  error: string | null;
  authVersion: number;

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
  isHydrating: false,
  error: null,
  authVersion: 0,

  setDemoMode: (enabled: boolean) => {
    const nextVersion = beginSession(!enabled);
    clearAppQueryCache();
    if (enabled) {
      set({ demoMode: true, error: null, authVersion: nextVersion });
      get().loginDemo("student");
    } else {
      if (typeof window !== "undefined") {
        sessionStorage.removeItem("accessToken");
      }
      set({
        demoMode: false,
        user: null,
        token: null,
        error: null,
        authVersion: nextVersion,
      });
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
    const versionOnStart = get().authVersion;

    if (get().demoMode) {
      try {
        const me = await mockApiService.getMe();
        if (get().authVersion === versionOnStart) {
          set({ user: me });
          return me;
        }
      } catch {
        return null;
      }
      return null;
    }

    set({ isHydrating: true });
    try {
      // First check if an existing access token works with GET /me
      let accessToken =
        typeof window !== "undefined"
          ? sessionStorage.getItem("accessToken")
          : null;

      if (!accessToken) {
        // Attempt to restore live session via HttpOnly refresh cookie
        accessToken = await attemptTokenRefresh();
      }

      if (accessToken) {
        const me = await liveApiService.getMe();
        if (get().authVersion === versionOnStart) {
          set({ user: me, token: accessToken, isHydrating: false });
          return me;
        }
      }
    } catch {
      // Session expired or unauthenticated
      if (isCurrentSession(versionOnStart) && typeof window !== "undefined") {
        sessionStorage.removeItem("accessToken");
      }
      if (get().authVersion === versionOnStart) {
        set({ user: null, token: null, isHydrating: false });
        clearAppQueryCache();
      }
      return null;
    } finally {
      if (get().authVersion === versionOnStart) {
        set({ isHydrating: false });
      }
    }
    return null;
  },

  loginDemo: async (role: "student" | "admin" = "student") => {
    const nextVersion = beginSession(false);
    clearAppQueryCache();
    set({ isLoading: true, error: null, authVersion: nextVersion });
    try {
      const email =
        role === "admin" ? "admin@ktb.edu.vn" : "student@ktb.edu.vn";
      const res = await mockApiService.login(email, "demo123");
      if (get().authVersion === nextVersion) {
        set({
          user: res.user,
          token: res.accessToken,
          demoMode: true,
          isLoading: false,
        });
      }
    } catch (err: any) {
      if (get().authVersion === nextVersion) {
        set({
          error: err.message || "Đăng nhập demo thất bại",
          isLoading: false,
        });
      }
    }
  },

  loginLive: async (email: string, pass: string) => {
    const nextVersion = beginSession(true);
    clearAppQueryCache();
    set({ isLoading: true, error: null, authVersion: nextVersion });
    try {
      const res = await liveApiService.login(email, pass);
      if (!commitAccessToken(res.accessToken, nextVersion)) return;
      // Hydrate full user details and stats from GET /me
      let fullUser = res.user;
      try {
        const me = await liveApiService.getMe();
        if (me) fullUser = me;
      } catch {
        // Fall back to brief user if /me fails
      }
      if (get().authVersion === nextVersion) {
        set({
          user: fullUser,
          token: res.accessToken,
          demoMode: false,
          isLoading: false,
        });
      }
    } catch (err: any) {
      if (get().authVersion === nextVersion) {
        const message =
          err?.error?.message ||
          err?.message ||
          "Không thể kết nối đến máy chủ backend (http://localhost:4000/api)";
        set({
          error: message,
          isLoading: false,
        });
      }
      throw err;
    }
  },

  registerLive: async (name: string, email: string, pass: string) => {
    const nextVersion = beginSession(true);
    clearAppQueryCache();
    set({ isLoading: true, error: null, authVersion: nextVersion });
    try {
      const res = await liveApiService.register(name, email, pass);
      if (!commitAccessToken(res.accessToken, nextVersion)) return;
      let fullUser = res.user;
      try {
        const me = await liveApiService.getMe();
        if (me) fullUser = me;
      } catch {
        // Fall back to brief user
      }
      if (get().authVersion === nextVersion) {
        set({
          user: fullUser,
          token: res.accessToken,
          demoMode: false,
          isLoading: false,
        });
      }
    } catch (err: any) {
      if (get().authVersion === nextVersion) {
        const message =
          err?.error?.message ||
          err?.message ||
          "Đăng ký thất bại. Vui lòng kiểm tra lại thông tin.";
        set({
          error: message,
          isLoading: false,
        });
      }
      throw err;
    }
  },

  logout: async () => {
    const nextVersion = beginSession(false);
    clearAppQueryCache();
    set({ isLoading: true, authVersion: nextVersion });
    try {
      if (get().demoMode) {
        await mockApiService.logout();
      } else {
        await liveApiService.logout();
      }
    } catch {
      // ignore logout errors
    } finally {
      if (get().authVersion === nextVersion) {
        set({
          user: null,
          token: null,
          isLoading: false,
          error: null,
        });
      }
    }
  },

  clearError: () => set({ error: null }),
}));

// Expiry and identity changes invalidate UI state before any delayed request can finish.
onSessionChange(() => {
  useAuthStore.setState({user: null, token: null, isLoading: false, isHydrating: false, authVersion: sessionGeneration()});
  clearAppQueryCache();
});
