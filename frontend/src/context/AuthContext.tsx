'use client';

import { createContext, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from 'react';
import { authApi } from '@/api/authApi';
import { tokenStore } from '@/api/tokenStore';
import type { User } from '@/types/api';

export type AuthStatus = 'loading' | 'authenticated' | 'unauthenticated';

export interface AuthContextValue {
  user: User | null;
  status: AuthStatus;
  login: (email: string, password: string) => Promise<void>;
  register: (fullName: string, email: string, password: string) => Promise<void>;
  logout: () => void;
}

export const AuthContext = createContext<AuthContextValue | null>(null);

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<User | null>(null);
  const [status, setStatus] = useState<AuthStatus>('loading');

  useEffect(() => {
    const unsubscribe = tokenStore.subscribe((u) => {
      setUser(u);
      setStatus(u ? 'authenticated' : 'unauthenticated');
    });

    const existing = tokenStore.getUser();
    setUser(existing);
    setStatus(existing ? 'authenticated' : 'unauthenticated');
    return unsubscribe;
  }, []);

  const login = useCallback(async (email: string, password: string) => {
    tokenStore.setSession(await authApi.login(email, password));
  }, []);

  const register = useCallback(async (fullName: string, email: string, password: string) => {
    tokenStore.setSession(await authApi.register(fullName, email, password));
  }, []);

  const logout = useCallback(() => tokenStore.clear(), []);

  const value = useMemo(() => ({ user, status, login, register, logout }), [user, status, login, register, logout]);
  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth(): AuthContextValue {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error('useAuth must be used inside <AuthProvider>');
  return ctx;
}
