import axios from "axios";

export const API_BASE_URL =
  process.env.NEXT_PUBLIC_API_URL || "http://localhost:4000/api";

export const apiClient = axios.create({
  baseURL: API_BASE_URL,
  headers: {
    "Content-Type": "application/json",
  },
  withCredentials: true, // for HttpOnly refresh cookie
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

// Interceptor to format errors consistently and support refresh-token rotation
let isRefreshing = false;
let failedQueue: Array<{
  resolve: (value?: any) => void;
  reject: (reason?: any) => void;
}> = [];

const processQueue = (error: any, token: string | null = null) => {
  failedQueue.forEach((prom) => {
    if (error) {
      prom.reject(error);
    } else {
      prom.resolve(token);
    }
  });
  failedQueue = [];
};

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
      if (isRefreshing) {
        return new Promise((resolve, reject) => {
          failedQueue.push({ resolve, reject });
        })
          .then((token) => {
            originalRequest.headers.Authorization = `Bearer ${token}`;
            return apiClient(originalRequest);
          })
          .catch((err) => Promise.reject(err));
      }

      originalRequest._retry = true;
      isRefreshing = true;

      try {
        const refreshRes = await axios.post(
          `${API_BASE_URL}/auth/refresh`,
          {},
          { withCredentials: true }
        );
        const newAccessToken = refreshRes.data.accessToken;
        if (newAccessToken && typeof window !== "undefined") {
          sessionStorage.setItem("accessToken", newAccessToken);
          originalRequest.headers.Authorization = `Bearer ${newAccessToken}`;
        }
        processQueue(null, newAccessToken);
        return apiClient(originalRequest);
      } catch (refreshErr) {
        processQueue(refreshErr, null);
        if (typeof window !== "undefined") {
          sessionStorage.removeItem("accessToken");
        }
        return Promise.reject(
          error.response?.data || {
            error: {
              code: "UNAUTHORIZED",
              message: "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.",
            },
          }
        );
      } finally {
        isRefreshing = false;
      }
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
