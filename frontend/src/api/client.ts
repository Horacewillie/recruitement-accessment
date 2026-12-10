import axios, { AxiosError, type InternalAxiosRequestConfig } from 'axios';
import { tokenStore } from './tokenStore';
import type { AuthResponse } from '@/types/api';

export const API_URL = process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5080';

export const api = axios.create({ baseURL: API_URL, headers: { 'Content-Type': 'application/json' } });

export const authClient = axios.create({ baseURL: API_URL, headers: { 'Content-Type': 'application/json' } });

type RetriableConfig = InternalAxiosRequestConfig & { _retried?: boolean };

let refreshInFlight: Promise<string> | null = null;

export function refreshAccessToken(): Promise<string> {
  if (!refreshInFlight) {
    const refreshToken = tokenStore.getRefreshToken();
    refreshInFlight = (
      refreshToken
        ? authClient.post<AuthResponse>('/api/auth/refresh', { refreshToken })
        : Promise.reject(new Error('No refresh token'))
    )
      .then(({ data }) => {
        tokenStore.setSession(data);
        return data.accessToken;
      })
      .catch((error: unknown) => {
        tokenStore.clear();
        throw error;
      })
      .finally(() => {
        refreshInFlight = null;
      });
  }
  return refreshInFlight;
}

api.interceptors.request.use((config) => {
  const token = tokenStore.getAccessToken();
  if (token) config.headers.Authorization = `Bearer ${token}`;
  return config;
});

api.interceptors.response.use(
  (response) => response,
  async (error: AxiosError) => {
    const config = error.config as RetriableConfig | undefined;
    if (error.response?.status !== 401 || !config || config._retried) {
      return Promise.reject(error);
    }

    config._retried = true;
    const token = await refreshAccessToken();
    config.headers.Authorization = `Bearer ${token}`;
    return api(config);
  },
);
