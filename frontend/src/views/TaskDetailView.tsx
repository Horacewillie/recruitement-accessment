'use client';

import Link from 'next/link';
import { useState } from 'react';
import { useRouter } from 'next/navigation';
import { tasksApi } from '@/api/tasksApi';
import { toApiError } from '@/api/errors';
import { Alert } from '@/components/Alert';
import { statusLabel } from '@/components/labels';
import { useApiQuery } from '@/hooks/useApiQuery';
import { formatDateTime } from '@/lib/dates';
import { paths } from '@/routes/paths';

export function TaskDetailView({ id }: { id: string }) {
  const router = useRouter();
  const { data: task, error, loading } = useApiQuery((signal) => tasksApi.get(id, signal), [id]);
  const [deleteError, setDeleteError] = useState<string | null>(null);

  const handleDelete = async () => {
    if (!task || !window.confirm(`Delete "${task.title}"?`)) return;
    try {
      await tasksApi.remove(task.id);
      router.push(paths.tasks);
    } catch (err) {
      setDeleteError(toApiError(err).message);
    }
  };

  if (loading) return <p className="muted">Loading…</p>;
  if (error) {
    return (
      <>
        <Alert>{error.status === 404 ? 'Task not found.' : error.message}</Alert>
        <Link href={paths.tasks}>Back to tasks</Link>
      </>
    );
  }
  if (!task) return null;

  return (
    <>
      <p>
        <Link href={paths.tasks}>← Back to tasks</Link>
      </p>
      <h1>{task.title}</h1>
      {deleteError && <Alert>{deleteError}</Alert>}
      <p>{task.description || <span className="muted">No description.</span>}</p>
      <ul>
        <li>
          Due: <span className={task.isOverdue ? 'overdue' : undefined}>{formatDateTime(task.dueDateUtc)}</span>
          {task.isOverdue && ' (overdue)'}
        </li>
        <li>Priority: {task.priority}</li>
        <li>Status: {statusLabel[task.status]}</li>
        <li className="muted">Created: {formatDateTime(task.createdAtUtc)}</li>
        <li className="muted">Updated: {formatDateTime(task.updatedAtUtc)}</li>
      </ul>
      <div className="row">
        <Link href={paths.editTask(task.id)}>Edit</Link>
        <button className="danger" onClick={() => void handleDelete()}>
          Delete
        </button>
      </div>
    </>
  );
}
