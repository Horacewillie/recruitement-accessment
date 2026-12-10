import { api } from './client';
import type {
  CreateTaskPayload,
  PagedResult,
  Task,
  TaskQuery,
  TaskSummary,
  UpdateTaskPayload,
} from '@/types/api';

/** Drops empty values so the URL only carries active filters. */
function toParams(query: TaskQuery): Record<string, string | number> {
  const params: Record<string, string | number> = {
    sortBy: query.sortBy,
    sortOrder: query.sortOrder,
    page: query.page,
    pageSize: query.pageSize,
  };
  if (query.search.trim()) params.search = query.search.trim();
  if (query.status) params.status = query.status;
  if (query.priority) params.priority = query.priority;
  return params;
}

export const tasksApi = {
  list: (query: TaskQuery, signal?: AbortSignal) =>
    api.get<PagedResult<Task>>('/api/tasks', { params: toParams(query), signal }).then((r) => r.data),

  get: (id: string, signal?: AbortSignal) => api.get<Task>(`/api/tasks/${id}`, { signal }).then((r) => r.data),

  summary: (signal?: AbortSignal) => api.get<TaskSummary>('/api/tasks/summary', { signal }).then((r) => r.data),

  create: (payload: CreateTaskPayload) => api.post<Task>('/api/tasks', payload).then((r) => r.data),

  update: (id: string, payload: UpdateTaskPayload) => api.put<Task>(`/api/tasks/${id}`, payload).then((r) => r.data),

  remove: (id: string) => api.delete<void>(`/api/tasks/${id}`),
};
