'use client';

import Link from 'next/link';
import type { ReactNode } from 'react';
import { useAuth } from '@/context/AuthContext';
import { paths } from '@/routes/paths';

export function AppLayout({ children }: { children: ReactNode }) {
  const { user, logout } = useAuth();
  return (
    <>
      <nav>
        <strong>Task Manager</strong>
        <Link href={paths.dashboard}>Dashboard</Link>
        <Link href={paths.tasks}>Tasks</Link>
        <span className="spacer" />
        <span className="muted hide-sm">{user?.fullName}</span>
        <button onClick={() => void logout()}>Log out</button>
      </nav>
      <main>{children}</main>
    </>
  );
}
