'use client';

import { useEffect, type ReactNode } from 'react';
import { useRouter } from 'next/navigation';
import { useAuth } from '@/context/AuthContext';
import { paths } from '@/routes/paths';

export function PublicLayout({ children }: { children: ReactNode }) {
  const { status } = useAuth();
  const router = useRouter();

  useEffect(() => {
    if (status === 'authenticated' && !window.location.search.includes('returnTo')) router.replace(paths.dashboard);
  }, [status, router]);

  return <main>{children}</main>;
}
