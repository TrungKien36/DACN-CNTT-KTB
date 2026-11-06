import axios from "axios";
import { beginSession, canRestoreSession, commitAccessToken, isCurrentSession, onSessionChange, sessionGeneration } from "./auth-session";

const cancelledSession = () => ({ error: { code: "SESSION_CHANGED", message: "Phiên đã thay đổi. Vui lòng thử lại." } });

export const API_BASE_URL =
  process.env.NEXT_PUBLIC_API_URL || "http://localhost:4000/api";

export const apiClient = axios.create({
  baseURL: API_BASE_URL,
  headers: {
    "Content-Type": "application/json",
  },
  withCredentials: true, // for HttpOnly refresh cookie ktb_refresh
  timeout: 10000,
});

// Interceptor to attach access token if available in memory / state
apiClient.interceptors.request.use((config) => {
  if (process.env.NEXT_PUBLIC_DEMO_ONLY === "true") return Promise.reject({error:{code:"DEMO_ONLY",message:"Bản demo này không kết nối máy chủ."}});
  const request = config as typeof config & { _sessionGeneration?: number };
  if (request._sessionGeneration === undefined) request._sessionGeneration = sessionGeneration();
  if (!isCurrentSession(request._sessionGeneration)) return Promise.reject(cancelledSession());
  if (typeof window !== "undefined") {
    const token = sessionStorage.getItem("accessToken");
    if (token) {
      config.headers.Authorization = `Bearer ${token}`;
    }
  }
  return config;
});

// Single-flight refresh promise with bounded timeout to avoid thundering herd
let refreshPromise: Promise<string | null> | null = null;
let refreshController: AbortController | null = null;
onSessionChange(() => {
  refreshController?.abort();
  refreshController = null;
  refreshPromise = null;
});

export async function attemptTokenRefresh(): Promise<string | null> {
  if (process.env.NEXT_PUBLIC_DEMO_ONLY === "true") return null;
  if (!canRestoreSession()) return null;
  if (refreshPromise) {
    return refreshPromise;
  }

  const version = sessionGeneration();
  const controller = new AbortController();
  refreshController = controller;
  const pending = (async () => {
    try {
      const res = await axios.post(
        `${API_BASE_URL}/auth/refresh`,
        {},
        {
          withCredentials: true,
          timeout: 6000,
          signal: controller.signal,
          headers: {
            "Content-Type": "application/json",
          },
        }
      );
      const newAccessToken = res.data?.accessToken;
      return typeof newAccessToken === "string" && commitAccessToken(newAccessToken, version) ? newAccessToken : null;
    } catch {
      if (isCurrentSession(version)) beginSession(false);
      return null;
    } finally {
      if (refreshController === controller) {
        refreshController = null;
        refreshPromise = null;
      }
    }
  })();

  refreshPromise = pending;
  return pending;
}

// Interceptor to format errors consistently and support single-flight refresh rotation
apiClient.interceptors.response.use(
  (response) => {
    const version = (response.config as typeof response.config & { _sessionGeneration?: number })._sessionGeneration;
    if (version !== undefined && !isCurrentSession(version)) return Promise.reject(cancelledSession());
    return response;
  },
  async (error) => {
    if (error?.error?.code) return Promise.reject(error);
    const originalRequest = error.config;
    if (originalRequest?._sessionGeneration !== undefined && !isCurrentSession(originalRequest._sessionGeneration)) {
      return Promise.reject(cancelledSession());
    }

    // Refresh token rotation on 401 if not already refreshing and not an auth endpoint
    if (
      error.response?.status === 401 &&
      originalRequest &&
      !originalRequest._retry &&
      !originalRequest.url?.includes("/auth/")
    ) {
      originalRequest._retry = true;

      const newAccessToken = await attemptTokenRefresh();
      if (newAccessToken && isCurrentSession(originalRequest._sessionGeneration)) {
        originalRequest.headers.Authorization = `Bearer ${newAccessToken}`;
        return apiClient(originalRequest);
      }

      return Promise.reject(
        error.response?.data || {
          error: {
            code: "UNAUTHORIZED",
            message: "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.",
          },
        }
      );
    }

    if (error.response?.status === 401 && originalRequest?._retry && !originalRequest.url?.includes("/auth/")) {
      beginSession(false);
    }
    if (error.response?.data?.error) {
      return Promise.reject(error.response.data);
    }
    const genericMessage =
      error.code === "ERR_NETWORK"
        ? "Không thể kết nối đến máy chủ backend (http://localhost:4000/api). Vui lòng kiểm tra dịch vụ backend."
        : error.message || "Đã xảy ra lỗi không xác định.";
    return Promise.reject({
      error: {
        code: error.code || "REQUEST_FAILED",
        message: genericMessage,
      },
    });
  }
);
