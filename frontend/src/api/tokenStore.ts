import type { AuthResponse, User } from '@/types/api';

/**
 * Access token lives in memory only (not readable after a reload, not persisted).
 * The refresh token and the user profile are kept in localStorage so a reload can
 * silently obtain a new access token. See README for the trade-offs.
 */
const REFRESH_KEY = 'tm.refreshToken';
const USER_KEY = 'tm.user';

type Listener = (user: User | null) => void;

let accessToken: string | null = null;
const listeners = new Set<Listener>();

const storage = (): Storage | null => (typeof window === 'undefined' ? null : window.localStorage);

export const tokenStore = {
  getAccessToken: () => accessToken,

  getRefreshToken: () => storage()?.getItem(REFRESH_KEY) ?? null,

  getUser(): User | null {
    const raw = storage()?.getItem(USER_KEY);
    if (!raw) return null;
    try {
      return JSON.parse(raw) as User;
    } catch {
      return null;
    }
  },

  setSession(auth: AuthResponse) {
    accessToken = auth.accessToken;
    storage()?.setItem(REFRESH_KEY, auth.refreshToken);
    storage()?.setItem(USER_KEY, JSON.stringify(auth.user));
    listeners.forEach((l) => l(auth.user));
  },

  clear() {
    accessToken = null;
    storage()?.removeItem(REFRESH_KEY);
    storage()?.removeItem(USER_KEY);
    listeners.forEach((l) => l(null));
  },

  subscribe(listener: Listener): () => void {
    listeners.add(listener);
    return () => listeners.delete(listener);
  },
};
