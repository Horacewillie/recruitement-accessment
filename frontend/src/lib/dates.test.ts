import { describe, expect, it } from 'vitest';
import { defaultDueInputValue, localInputToUtcIso, parseLocalInput, toLocalInputValue } from './dates';

// vitest.config sets TZ=America/New_York (UTC-5 in winter, UTC-4 in summer).
describe('dates', () => {
  it('converts a local wall-clock time to the correct UTC instant', () => {
    expect(localInputToUtcIso('2026-01-15T09:30')).toBe('2026-01-15T14:30:00.000Z');
    expect(localInputToUtcIso('2026-07-15T09:30')).toBe('2026-07-15T13:30:00.000Z'); // DST
  });

  it('does not shift the calendar day for late-evening local times', () => {
    // 23:00 in New York is already the next day in UTC; the round trip must keep the 15th.
    const iso = localInputToUtcIso('2026-01-15T23:00');
    expect(iso).toBe('2026-01-16T04:00:00.000Z');
    expect(toLocalInputValue(iso)).toBe('2026-01-15T23:00');
  });

  it('round-trips UTC values from the API', () => {
    expect(toLocalInputValue('2026-03-01T00:15:00Z')).toBe('2026-02-28T19:15');
  });

  it('rejects malformed or impossible dates', () => {
    expect(parseLocalInput('')).toBeNull();
    expect(parseLocalInput('2026-02-31T10:00')).toBeNull();
    expect(parseLocalInput('15/01/2026 10:00')).toBeNull();
  });

  it('defaults new tasks to tomorrow at 17:00 local', () => {
    expect(defaultDueInputValue(new Date(2026, 0, 31, 22, 0))).toBe('2026-02-01T17:00');
  });
});
