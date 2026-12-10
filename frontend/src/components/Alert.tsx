import type { ReactNode } from 'react';

export function Alert({ kind = 'error', children }: { kind?: 'error' | 'warning'; children: ReactNode }) {
  return (
    <div className={`alert ${kind}`} role="alert">
      {children}
    </div>
  );
}
