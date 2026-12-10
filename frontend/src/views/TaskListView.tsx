'use client';

import Link from 'next/link';
import { useEffect, useState } from 'react';
import { tasksApi } from '@/api/tasksApi';
import { toApiError } from '@/api/errors';
import { Alert } from '@/components/Alert';
import { Pagination } from '@/components/Pagination';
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

  const { data, error, loading, reload } = useApiQuery((signal) => tasksApi.list(query, signal), [query]);

  const handleDelete = async (task: Task) => {
    if (!window.confirm(`Delete "${task.title}"?`)) return;
    setActionError(null);
    try {
      await tasksApi.remove(task.id);
      // Deleting the last row of a page: step back instead of showing an empty page.
      if (data && data.items.length === 1 && query.page > 1) setFilter('page', query.page - 1);
      else reload();
    } catch (err) {
      setActionError(toApiError(err).message);
    }
  };

  const hasFilters = Boolean(query.search || query.status || query.priority);

  return (
    <>
      <div className="row" style={{ justifyContent: 'space-between' }}>
        <h1>Tasks</h1>
        <Link href={paths.newTask}>+ New task</Link>
      </div>

      <div className="toolbar">
        <input
          type="search"
          placeholder="Search title…"
          aria-label="Search"
          value={searchInput}
          onChange={(e) => setSearchInput(e.target.value)}
        />
        <select aria-label="Status" value={query.status} onChange={(e) => setFilter('status', e.target.value as typeof query.status)}>
          <option value="">All statuses</option>
          {TASK_STATUSES.map((s) => (
            <option key={s} value={s}>
              {statusLabel[s]}
            </option>
          ))}
        </select>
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
        </select>
        <select aria-label="Sort by" value={query.sortBy} onChange={(e) => setFilter('sortBy', e.target.value as SortField)}>
          <option value="dueDate">Sort: Due date</option>
          <option value="priority">Sort: Priority</option>
          <option value="createdAt">Sort: Created</option>
        </select>
        <select aria-label="Sort order" value={query.sortOrder} onChange={(e) => setFilter('sortOrder', e.target.value as SortOrder)}>
          <option value="asc">Ascending</option>
          <option value="desc">Descending</option>
        </select>
      </div>

      {actionError && <Alert>{actionError}</Alert>}
      {error && (
        <Alert>
          Could not load tasks: {error.message} <button onClick={reload}>Retry</button>
        </Alert>
      )}
      {loading && !data && <p className="muted">Loading tasks…</p>}

      {data && data.items.length === 0 && (
        <p className="muted">
          {hasFilters ? 'No tasks match your filters.' : 'You have no tasks yet. '}
          {!hasFilters && <Link href={paths.newTask}>Create your first task</Link>}
        </p>
      )}

      {data && data.items.length > 0 && (
        <table style={{ opacity: loading ? 0.6 : 1 }}>
          <thead>
            <tr>
              <th>Title</th>
              <th>Due</th>
              <th className="hide-sm">Priority</th>
              <th>Status</th>
              <th />
            </tr>
          </thead>
          <tbody>
            {data.items.map((task) => (
              <tr key={task.id}>
                <td>
                  <Link href={paths.task(task.id)}>{task.title}</Link>
                </td>
                <td className={task.isOverdue ? 'overdue' : undefined}>
                  {formatDateTime(task.dueDateUtc)}
                  {task.isOverdue && ' (overdue)'}
                </td>
                <td className="hide-sm">{task.priority}</td>
                <td>{statusLabel[task.status]}</td>
                <td>
                  <div className="row">
                    <Link href={paths.editTask(task.id)}>Edit</Link>
                    <button className="danger" onClick={() => void handleDelete(task)}>
                      Delete
                    </button>
                  </div>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}

      {data && (
        <Pagination
          page={data.page}
          totalPages={data.totalPages}
          totalCount={data.totalCount}
          onChange={(page) => setFilter('page', page)}
        />
      )}
    </>
  );
}
