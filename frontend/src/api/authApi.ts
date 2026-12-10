import { authClient } from './client';
import type { AuthResponse } from '@/types/api';

export const authApi = {
  login: (email: string, password: string) =>
    authClient.post<AuthResponse>('/api/auth/login', { email, password }).then((r) => r.data),

  register: (fullName: string, email: string, password: string) =>
    authClient.post<AuthResponse>('/api/auth/register', { fullName, email, password }).then((r) => r.data),

  logout: (refreshToken: string) => authClient.post<void>('/api/auth/logout', { refreshToken }),
};
