import { useCallback, useState } from 'react';
import type { TaskQuery } from '@/types/api';

export const DEFAULT_TASK_QUERY: TaskQuery = {
  search: '',
  status: '',
  priority: '',
  sortBy: 'dueDate',
  sortOrder: 'asc',
  page: 1,
  pageSize: 10,
};

/** List query state. Changing any filter resets to page 1. */
export function useTaskQuery(initial: TaskQuery = DEFAULT_TASK_QUERY) {
  const [query, setQuery] = useState<TaskQuery>(initial);

  const setFilter = useCallback(<K extends keyof TaskQuery>(key: K, value: TaskQuery[K]) => {
    setQuery((q) => (q[key] === value ? q : { ...q, [key]: value, page: key === 'page' ? (value as number) : 1 }));
  }, []);

  return { query, setFilter };
}
