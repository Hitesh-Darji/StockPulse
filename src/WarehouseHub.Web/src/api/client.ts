import axios from 'axios';
import { clearStoredTokens, getStoredRefreshToken, getStoredToken, setStoredTokens } from '../utils/authStorage';

export const apiClient = axios.create({
  baseURL: import.meta.env.VITE_API_BASE_URL ?? '/api/v1',
  timeout: 15000,
});

export type ApiResponse<T> = {
  success: boolean;
  message: string;
  data: T;
  errors: string[];
  traceId: string;
  timestamp: string;
};

let refreshing: Promise<string | null> | null = null;

apiClient.interceptors.response.use(
  (response) => response,
  async (error) => {
    const original = error.config as { _retry?: boolean; headers?: Record<string, string> } | undefined;
    if (error.response?.status === 401 && original && !original._retry) {
      const refreshToken = getStoredRefreshToken();
      if (!refreshToken) {
        clearStoredTokens();
        return Promise.reject(error);
      }

      original._retry = true;
      refreshing ??= axios
        .post<ApiResponse<{ accessToken: string; refreshToken: string }>>(
          `${apiClient.defaults.baseURL}/auth/refresh`,
          { refreshToken },
        )
        .then((res) => {
          const { accessToken, refreshToken: newRefresh } = res.data.data;
          setStoredTokens(accessToken, newRefresh);
          apiClient.defaults.headers.common.Authorization = `Bearer ${accessToken}`;
          return accessToken;
        })
        .catch(() => {
          clearStoredTokens();
          return null;
        })
        .finally(() => {
          refreshing = null;
        });

      const token = await refreshing;
      if (token && original.headers) {
        original.headers.Authorization = `Bearer ${token}`;
        return apiClient(original);
      }
    }

    return Promise.reject(error);
  },
);

// Restore auth header on module load
const existing = getStoredToken();
if (existing) {
  apiClient.defaults.headers.common.Authorization = `Bearer ${existing}`;
}
