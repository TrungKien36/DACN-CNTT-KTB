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

// Interceptor to format errors consistently according to API-CONTRACT
apiClient.interceptors.response.use(
  (response) => response,
  (error) => {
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
