import type { FieldErrors, TaskFormValues } from '@/lib/validation';

export function mapTaskFieldErrors(apiErrors: Record<string, string>): FieldErrors<TaskFormValues> {
  return {
    title: apiErrors.title,
    description: apiErrors.description,
    dueLocal: apiErrors.dueDateUtc,
    status: apiErrors.status,
  };
}
