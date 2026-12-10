import type { AuthResponse, User } from '@/types/api';

const SESSION_KEY = 'tm.session';

type Listener = (user: User | null) => void;

interface StoredSession {
  accessToken: string;
  expiresAtUtc: string;
  user: User;
}

const listeners = new Set<Listener>();

const storage = (): Storage | null => (typeof window === 'undefined' ? null : window.sessionStorage);

function read(): StoredSession | null {
  const raw = storage()?.getItem(SESSION_KEY);
  if (!raw) return null;
  try {
    const session = JSON.parse(raw) as StoredSession;
    return new Date(session.expiresAtUtc).getTime() > Date.now() ? session : null;
  } catch {
    return null;
  }
}

export const tokenStore = {
  getAccessToken: () => read()?.accessToken ?? null,

  getUser: () => read()?.user ?? null,

  setSession(auth: AuthResponse) {
    const session: StoredSession = {
      accessToken: auth.accessToken,
      expiresAtUtc: auth.accessTokenExpiresAtUtc,
      user: auth.user,
    };
    storage()?.setItem(SESSION_KEY, JSON.stringify(session));
    listeners.forEach((l) => l(auth.user));
  },

  clear() {
    storage()?.removeItem(SESSION_KEY);
    listeners.forEach((l) => l(null));
  },

  subscribe(listener: Listener): () => void {
    listeners.add(listener);
    return () => listeners.delete(listener);
  },
};
