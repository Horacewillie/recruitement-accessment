export const TASK_STATUSES = ['Pending', 'InProgress', 'Completed'] as const;
export const TASK_PRIORITIES = ['Low', 'Medium', 'High'] as const;
export const SORT_FIELDS = ['dueDate', 'priority', 'createdAt'] as const;

export type TaskStatus = (typeof TASK_STATUSES)[number];
export type TaskPriority = (typeof TASK_PRIORITIES)[number];
export type SortField = (typeof SORT_FIELDS)[number];
export type SortOrder = 'asc' | 'desc';

export interface User {
  id: string;
  fullName: string;
  email: string;
}

export interface AuthResponse {
  accessToken: string;
  accessTokenExpiresAtUtc: string;
  refreshToken: string;
  refreshTokenExpiresAtUtc: string;
  user: User;
}

export interface Task {
  id: string;
  title: string;
  description: string | null;
  /** ISO-8601 instant in UTC. */
  dueDateUtc: string;
  priority: TaskPriority;
  status: TaskStatus;
  isOverdue: boolean;
  createdAtUtc: string;
  updatedAtUtc: string;
  /** Base64 SQL Server rowversion, echoed back on update for optimistic concurrency. */
  rowVersion: string;
}

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export interface TaskSummary {
  total: number;
  pending: number;
  inProgress: number;
  completed: number;
  overdue: number;
}

export interface TaskQuery {
  search: string;
  status: TaskStatus | '';
  priority: TaskPriority | '';
  sortBy: SortField;
  sortOrder: SortOrder;
  page: number;
  pageSize: number;
}

export interface CreateTaskPayload {
  title: string;
  description: string | null;
  dueDateUtc: string;
  priority: TaskPriority;
}

export interface UpdateTaskPayload extends CreateTaskPayload {
  status: TaskStatus;
  rowVersion: string;
}

/** RFC 9457 problem document as returned by the API. */
export interface ProblemDetails {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  instance?: string;
  traceId?: string;
  errors?: Record<string, string[]>;
}
