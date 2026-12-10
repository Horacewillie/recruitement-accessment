import type { TaskStatus } from '@/types/api';

export const statusLabel: Record<TaskStatus, string> = {
  Pending: 'Pending',
  InProgress: 'In Progress',
  Completed: 'Completed',
};
