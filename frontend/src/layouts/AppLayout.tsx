'use client';

import type { ReactNode } from 'react';
import { useAuth } from '@/context/AuthContext';

export function AppLayout({ children }: { children: ReactNode }) {
  const { user, logout } = useAuth();
  return (
    <main>
      <p>
        Logged in as {user?.fullName} <button onClick={() => void logout()}>Log out</button>
      </p>
      {children}
    </main>
  );
}
