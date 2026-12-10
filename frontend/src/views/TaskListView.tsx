'use client';

import Link from 'next/link';
import { useEffect, useState } from 'react';
import { tasksApi } from '@/api/tasksApi';
import { toApiError } from '@/api/errors';
import { statusLabel } from '@/components/labels';
import { useApiQuery } from '@/hooks/useApiQuery';
import { useDebounce } from '@/hooks/useDebounce';
import { useTaskQuery } from '@/hooks/useTaskQuery';
import { formatDateTime } from '@/lib/dates';
import { paths } from '@/routes/paths';
import { TASK_PRIORITIES, TASK_STATUSES, type SortField, type SortOrder, type Task } from '@/types/api';

export function TaskListView() {
  const { query, setFilter } = useTaskQuery();
  const [searchInput, setSearchInput] = useState('');
  const debouncedSearch = useDebounce(searchInput, 350);
  const [actionError, setActionError] = useState<string | null>(null);

  useEffect(() => setFilter('search', debouncedSearch), [debouncedSearch, setFilter]);

  const list = useApiQuery((signal) => tasksApi.list(query, signal), [query]);
  const summary = useApiQuery((signal) => tasksApi.summary(signal), []);

  const handleDelete = async (task: Task) => {
    if (!window.confirm(`Delete "${task.title}"?`)) return;
    setActionError(null);
    try {
      await tasksApi.remove(task.id);
      summary.reload();
      if (list.data && list.data.items.length === 1 && query.page > 1) setFilter('page', query.page - 1);
      else list.reload();
    } catch (err) {
      setActionError(toApiError(err).message);
    }
  };

  const s = summary.data;
  const data = list.data;

  return (
    <>
      <h1>My tasks</h1>

      {s && (
        <p>
          Total: {s.total} | Pending: {s.pending} | In progress: {s.inProgress} | Completed: {s.completed} |{' '}
          <span className={s.overdue > 0 ? 'error' : undefined}>Overdue: {s.overdue}</span>
        </p>
      )}
      {summary.error && <p className="error">Could not load summary: {summary.error.message}</p>}

      <p>
        <Link href={paths.newTask}>New task</Link>
      </p>

      <div>
        <input
          type="search"
          placeholder="Search title"
          aria-label="Search"
          value={searchInput}
          onChange={(e) => setSearchInput(e.target.value)}
        />{' '}
        <select aria-label="Status" value={query.status} onChange={(e) => setFilter('status', e.target.value as typeof query.status)}>
          <option value="">All statuses</option>
          {TASK_STATUSES.map((st) => (
            <option key={st} value={st}>
              {statusLabel[st]}
            </option>
          ))}
        </select>{' '}
        <select
          aria-label="Priority"
          value={query.priority}
          onChange={(e) => setFilter('priority', e.target.value as typeof query.priority)}
        >
          <option value="">All priorities</option>
          {TASK_PRIORITIES.map((p) => (
            <option key={p} value={p}>
              {p}
            </option>
          ))}
        </select>{' '}
        <select aria-label="Sort by" value={query.sortBy} onChange={(e) => setFilter('sortBy', e.target.value as SortField)}>
          <option value="dueDate">Due date</option>
          <option value="priority">Priority</option>
          <option value="createdAt">Created</option>
        </select>{' '}
        <select aria-label="Sort order" value={query.sortOrder} onChange={(e) => setFilter('sortOrder', e.target.value as SortOrder)}>
          <option value="asc">Asc</option>
          <option value="desc">Desc</option>
        </select>
      </div>

      {actionError && <p className="error">{actionError}</p>}
      {list.error && (
        <p className="error">
          Could not load tasks: {list.error.message} <button onClick={list.reload}>Retry</button>
        </p>
      )}
      {list.loading && !data && <p>Loading...</p>}
      {data && data.items.length === 0 && <p>No tasks found.</p>}

      {data && data.items.length > 0 && (
        <table>
          <thead>
            <tr>
              <th>Title</th>
              <th>Due</th>
              <th>Priority</th>
              <th>Status</th>
              <th />
            </tr>
          </thead>
          <tbody>
            {data.items.map((task) => (
              <tr key={task.id}>
                <td>{task.title}</td>
                <td className={task.isOverdue ? 'error' : undefined}>
                  {formatDateTime(task.dueDateUtc)}
                  {task.isOverdue && ' (overdue)'}
                </td>
                <td>{task.priority}</td>
                <td>{statusLabel[task.status]}</td>
                <td>
                  <Link href={paths.editTask(task.id)}>Edit</Link>{' '}
                  <button onClick={() => void handleDelete(task)}>Delete</button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}

      {data && data.totalCount > 0 && (
        <p>
          <button disabled={data.page <= 1} onClick={() => setFilter('page', data.page - 1)}>
            Prev
          </button>{' '}
          Page {data.page} of {data.totalPages}{' '}
          <button disabled={data.page >= data.totalPages} onClick={() => setFilter('page', data.page + 1)}>
            Next
          </button>
        </p>
      )}
    </>
  );
}
