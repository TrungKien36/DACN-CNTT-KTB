import axios from "axios";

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

export async function attemptTokenRefresh(): Promise<string | null> {
  if (refreshPromise) {
    return refreshPromise;
  }

  refreshPromise = (async () => {
    try {
      const res = await axios.post(
        `${API_BASE_URL}/auth/refresh`,
        {},
        {
          withCredentials: true,
          timeout: 6000,
          headers: {
            "Content-Type": "application/json",
          },
        }
      );
      const newAccessToken = res.data?.accessToken;
      if (newAccessToken && typeof window !== "undefined") {
        sessionStorage.setItem("accessToken", newAccessToken);
      }
      return newAccessToken || null;
    } catch {
      if (typeof window !== "undefined") {
        sessionStorage.removeItem("accessToken");
      }
      return null;
    } finally {
      refreshPromise = null;
    }
  })();

  return refreshPromise;
}

// Interceptor to format errors consistently and support single-flight refresh rotation
apiClient.interceptors.response.use(
  (response) => response,
  async (error) => {
    const originalRequest = error.config;

    // Refresh token rotation on 401 if not already refreshing and not an auth endpoint
    if (
      error.response?.status === 401 &&
      originalRequest &&
      !originalRequest._retry &&
      !originalRequest.url?.includes("/auth/")
    ) {
      originalRequest._retry = true;

      const newAccessToken = await attemptTokenRefresh();
      if (newAccessToken) {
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
