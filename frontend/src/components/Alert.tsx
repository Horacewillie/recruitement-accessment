import type { ReactNode } from 'react';

export function Alert({ children }: { kind?: 'error' | 'warning'; children: ReactNode }) {
  return (
    <div className="error" role="alert">
      {children}
    </div>
  );
}
