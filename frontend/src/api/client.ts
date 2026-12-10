import axios, { AxiosError } from 'axios';
import { tokenStore } from './tokenStore';

export const API_URL = process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5080';

export const api = axios.create({ baseURL: API_URL, headers: { 'Content-Type': 'application/json' } });

export const authClient = axios.create({ baseURL: API_URL, headers: { 'Content-Type': 'application/json' } });

api.interceptors.request.use((config) => {
  const token = tokenStore.getAccessToken();
  if (token) config.headers.Authorization = `Bearer ${token}`;
  return config;
});

api.interceptors.response.use(
  (response) => response,
  (error: AxiosError) => {
    if (error.response?.status === 401) tokenStore.clear();
    return Promise.reject(error);
  },
);
