import { describe, expect, it } from 'vitest';
import { localInputToUtcIso, toLocalInputValue } from './dates';

describe('dates', () => {
  it('does not shift the calendar day for late-evening local times', () => {
    const iso = localInputToUtcIso('2026-01-15T23:00');
    expect(iso).toBe('2026-01-16T04:00:00.000Z');
    expect(toLocalInputValue(iso)).toBe('2026-01-15T23:00');
  });
});
