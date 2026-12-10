import { describe, expect, it } from 'vitest';
import { localInputToUtcIso, toLocalInputValue } from './dates';

// vitest.config sets TZ=America/New_York (UTC-5 in winter, UTC-4 in summer).
describe('dates', () => {
  it('does not shift the calendar day for late-evening local times', () => {
    // 23:00 in New York is already the next day in UTC; the round trip must keep the 15th.
    const iso = localInputToUtcIso('2026-01-15T23:00');
    expect(iso).toBe('2026-01-16T04:00:00.000Z');
    expect(toLocalInputValue(iso)).toBe('2026-01-15T23:00');
  });
});
