import axios, { AxiosError, type InternalAxiosRequestConfig } from 'axios';
import { tokenStore } from './tokenStore';
import type { AuthResponse } from '@/types/api';

export const API_URL = process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5080';

/** Main client: attaches the access token and transparently refreshes it on 401. */
export const api = axios.create({ baseURL: API_URL, headers: { 'Content-Type': 'application/json' } });

/** Bare client for auth endpoints, so a failing refresh can never recurse into the interceptor. */
export const authClient = axios.create({ baseURL: API_URL, headers: { 'Content-Type': 'application/json' } });

type RetriableConfig = InternalAxiosRequestConfig & { _retried?: boolean };

let refreshInFlight: Promise<string> | null = null;

/**
 * Exchanges the refresh token for a new pair. Concurrent callers share the same
 * in-flight promise, so N parallel 401s trigger exactly one /refresh call and all
 * N requests are replayed once it resolves.
 */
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
        tokenStore.clear(); // AuthContext observes this and the route guard redirects to /login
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
    const token = await refreshAccessToken(); // rejects -> session cleared, original error surfaces below
    config.headers.Authorization = `Bearer ${token}`;
    return api(config);
  },
);
