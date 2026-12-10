import { parseLocalInput } from './dates';
import type { TaskPriority, TaskStatus } from '@/types/api';

/** Mirrors the backend rules (FluentValidation + domain invariants). */
export const RULES = {
  fullNameMax: 150,
  emailMax: 256,
  passwordMin: 8,
  passwordMax: 128,
  titleMax: 200,
  descriptionMax: 2000,
} as const;

export type FieldErrors<T> = Partial<Record<keyof T, string>>;

const EMAIL = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;

export interface LoginValues {
  email: string;
  password: string;
}

export interface RegisterValues extends LoginValues {
  fullName: string;
  confirmPassword: string;
}

export interface TaskFormValues {
  title: string;
  description: string;
  dueLocal: string;
  priority: TaskPriority;
  status: TaskStatus;
}

function validateEmail(email: string): string | undefined {
  if (!email.trim()) return 'Email is required.';
  if (email.length > RULES.emailMax || !EMAIL.test(email.trim())) return 'Enter a valid email address.';
  return undefined;
}

export function validateLogin(values: LoginValues): FieldErrors<LoginValues> {
  const errors: FieldErrors<LoginValues> = {};
  const email = validateEmail(values.email);
  if (email) errors.email = email;
  if (!values.password) errors.password = 'Password is required.';
  return errors;
}

export function validateRegister(values: RegisterValues): FieldErrors<RegisterValues> {
  const errors: FieldErrors<RegisterValues> = {};
  if (!values.fullName.trim()) errors.fullName = 'Full name is required.';
  else if (values.fullName.trim().length > RULES.fullNameMax)
    errors.fullName = `Full name must be at most ${RULES.fullNameMax} characters.`;

  const email = validateEmail(values.email);
  if (email) errors.email = email;

  const pw = values.password;
  if (!pw) errors.password = 'Password is required.';
  else if (pw.length < RULES.passwordMin) errors.password = `Password must be at least ${RULES.passwordMin} characters.`;
  else if (pw.length > RULES.passwordMax) errors.password = `Password must be at most ${RULES.passwordMax} characters.`;
  else if (!/[A-Za-z]/.test(pw) || !/[0-9]/.test(pw)) errors.password = 'Password must contain a letter and a digit.';

  if (values.confirmPassword !== pw) errors.confirmPassword = 'Passwords do not match.';
  return errors;
}

export function validateTask(
  values: TaskFormValues,
  options: { originalDueLocal?: string; now?: Date } = {},
): FieldErrors<TaskFormValues> {
  const errors: FieldErrors<TaskFormValues> = {};
  const now = options.now ?? new Date();

  if (!values.title.trim()) errors.title = 'Title is required.';
  else if (values.title.trim().length > RULES.titleMax) errors.title = `Title must be at most ${RULES.titleMax} characters.`;

  if (values.description.trim().length > RULES.descriptionMax)
    errors.description = `Description must be at most ${RULES.descriptionMax} characters.`;

  const due = parseLocalInput(values.dueLocal);
  if (!values.dueLocal) errors.dueLocal = 'Due date is required.';
  else if (!due) errors.dueLocal = 'Enter a valid date and time.';
  else if (values.dueLocal !== options.originalDueLocal && due.getTime() < now.getTime())
    // Same rule as the API: a new or changed due date cannot be in the past.
    errors.dueLocal = 'Due date cannot be in the past.';

  return errors;
}

export const hasErrors = (errors: object) => Object.values(errors).some(Boolean);
