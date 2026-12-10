import { describe, expect, it } from 'vitest';
import { hasErrors, validateRegister, validateTask, type TaskFormValues } from './validation';

const task = (overrides: Partial<TaskFormValues> = {}): TaskFormValues => ({
  title: 'Task',
  description: '',
  dueLocal: '2026-06-01T10:00',
  priority: 'Medium',
  status: 'Pending',
  ...overrides,
});

const now = new Date(2026, 4, 1, 12, 0); // 2026-05-01 12:00 local

describe('validateRegister', () => {
  it('mirrors the backend password policy', () => {
    const base = { fullName: 'Jane', email: 'jane@example.com', confirmPassword: '' };
    expect(validateRegister({ ...base, password: 'short1', confirmPassword: 'short1' }).password).toBeDefined();
    expect(validateRegister({ ...base, password: 'onlyletters', confirmPassword: 'onlyletters' }).password).toBeDefined();
    expect(hasErrors(validateRegister({ ...base, password: 'Password1', confirmPassword: 'Password1' }))).toBe(false);
  });

  it('requires matching confirmation and a valid email', () => {
    const errors = validateRegister({ fullName: 'Jane', email: 'nope', password: 'Password1', confirmPassword: 'x' });
    expect(errors.email).toBeDefined();
    expect(errors.confirmPassword).toBeDefined();
  });
});

describe('validateTask', () => {
  it('accepts a valid task', () => {
    expect(hasErrors(validateTask(task(), { now }))).toBe(false);
  });

  it('requires a title and limits its length', () => {
    expect(validateTask(task({ title: '  ' }), { now }).title).toBe('Title is required.');
    expect(validateTask(task({ title: 'a'.repeat(201) }), { now }).title).toBeDefined();
  });

  it('rejects a past due date on create', () => {
    expect(validateTask(task({ dueLocal: '2026-04-30T10:00' }), { now }).dueLocal).toBe('Due date cannot be in the past.');
  });

  it('allows keeping an existing past due date when editing', () => {
    const past = '2026-04-30T10:00';
    expect(validateTask(task({ dueLocal: past }), { now, originalDueLocal: past }).dueLocal).toBeUndefined();
  });
});
