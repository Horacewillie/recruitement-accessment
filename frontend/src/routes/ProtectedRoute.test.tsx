import { render, screen } from '@testing-library/react';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { AuthContext, type AuthContextValue, type AuthStatus } from '@/context/AuthContext';
import { ProtectedRoute } from './ProtectedRoute';

const replace = vi.fn();
vi.mock('next/navigation', () => ({
  useRouter: () => ({ replace }),
  usePathname: () => '/tasks',
}));

const renderWith = (status: AuthStatus) => {
  const value: AuthContextValue = {
    status,
    user: null,
    login: vi.fn(),
    register: vi.fn(),
    logout: vi.fn(),
  };
  return render(
    <AuthContext.Provider value={value}>
      <ProtectedRoute>
        <p>secret</p>
      </ProtectedRoute>
    </AuthContext.Provider>,
  );
};

describe('ProtectedRoute', () => {
  beforeEach(() => replace.mockReset());

  it('redirects anonymous users to login with a returnTo', () => {
    renderWith('unauthenticated');
    expect(screen.queryByText('secret')).not.toBeInTheDocument();
    expect(replace).toHaveBeenCalledWith('/login?returnTo=%2Ftasks');
  });

  it('waits while the session is being restored', () => {
    renderWith('loading');
    expect(screen.getByText('Loading…')).toBeInTheDocument();
    expect(replace).not.toHaveBeenCalled();
  });

  it('renders children for signed-in users', () => {
    renderWith('authenticated');
    expect(screen.getByText('secret')).toBeInTheDocument();
  });
});
