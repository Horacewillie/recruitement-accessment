import { AxiosError, type AxiosAdapter, type InternalAxiosRequestConfig } from 'axios';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { api, authClient } from './client';
import { tokenStore } from './tokenStore';
import type { AuthResponse } from '@/types/api';

const session = (access: string, refresh: string): AuthResponse => ({
  accessToken: access,
  accessTokenExpiresAtUtc: '',
  refreshToken: refresh,
  refreshTokenExpiresAtUtc: '',
  user: { id: '1', fullName: 'Jane', email: 'jane@example.com' },
});

const respond = (config: InternalAxiosRequestConfig, status: number, data: unknown = {}) => {
  const response = { data, status, statusText: '', headers: {}, config };
  if (status >= 400) {
    return Promise.reject(new AxiosError('error', String(status), config, null, response));
  }
  return Promise.resolve(response);
};

describe('api client refresh interceptor', () => {
  const originalApiAdapter = api.defaults.adapter;
  const originalAuthAdapter = authClient.defaults.adapter;

  beforeEach(() => tokenStore.setSession(session('expired', 'refresh-1')));
  afterEach(() => {
    api.defaults.adapter = originalApiAdapter;
    authClient.defaults.adapter = originalAuthAdapter;
    tokenStore.clear();
  });

  it('refreshes once for concurrent 401s and replays every request', async () => {
    const refreshAdapter = vi.fn<AxiosAdapter>(async (config) => {
      await new Promise((r) => setTimeout(r, 10));
      return respond(config, 200, session('fresh', 'refresh-2'));
    });
    authClient.defaults.adapter = refreshAdapter;
    api.defaults.adapter = (config) =>
      config.headers.Authorization === 'Bearer fresh' ? respond(config, 200, { url: config.url }) : respond(config, 401);

    const results = await Promise.all([api.get('/a'), api.get('/b'), api.get('/c')]);

    expect(refreshAdapter).toHaveBeenCalledTimes(1);
    expect(results.map((r) => r.data.url)).toEqual(['/a', '/b', '/c']);
    expect(tokenStore.getRefreshToken()).toBe('refresh-2');
  });

  it('clears the session when refresh fails', async () => {
    const onChange = vi.fn();
    const unsubscribe = tokenStore.subscribe(onChange);
    authClient.defaults.adapter = (config) => respond(config, 401);
    api.defaults.adapter = (config) => respond(config, 401);

    await expect(api.get('/a')).rejects.toBeDefined();

    expect(tokenStore.getRefreshToken()).toBeNull();
    expect(onChange).toHaveBeenLastCalledWith(null);
    unsubscribe();
  });

  it('does not try to refresh for non-401 errors', async () => {
    const refreshAdapter = vi.fn<AxiosAdapter>();
    authClient.defaults.adapter = refreshAdapter;
    api.defaults.adapter = (config) => respond(config, 409);

    await expect(api.get('/a')).rejects.toMatchObject({ response: { status: 409 } });
    expect(refreshAdapter).not.toHaveBeenCalled();
  });
});
