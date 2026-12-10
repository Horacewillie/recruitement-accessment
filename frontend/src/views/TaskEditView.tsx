'use client';

import Link from 'next/link';
import { useState } from 'react';
import { useRouter } from 'next/navigation';
import { tasksApi } from '@/api/tasksApi';
import { toApiError } from '@/api/errors';
import { Alert } from '@/components/Alert';
import { TaskForm, type TaskFormSubmit } from '@/components/TaskForm';
import { useApiQuery } from '@/hooks/useApiQuery';
import { toLocalInputValue } from '@/lib/dates';
import type { FieldErrors, TaskFormValues } from '@/lib/validation';
import { paths } from '@/routes/paths';
import type { Task } from '@/types/api';
import { mapTaskFieldErrors } from './taskFieldErrors';

const toFormValues = (task: Task): TaskFormValues => ({
  title: task.title,
  description: task.description ?? '',
  dueLocal: toLocalInputValue(task.dueDateUtc),
  priority: task.priority,
  status: task.status,
});

export function TaskEditView({ id }: { id: string }) {
  const router = useRouter();
  const { data: loaded, error, loading } = useApiQuery((signal) => tasksApi.get(id, signal), [id]);

  // The version currently being edited; replaced when the user reloads after a conflict.
  const [latest, setLatest] = useState<Task | null>(null);
  const task = latest ?? loaded;

  const [formKey, setFormKey] = useState(0);
  const [submitting, setSubmitting] = useState(false);
  const [apiError, setApiError] = useState<string | null>(null);
  const [serverErrors, setServerErrors] = useState<FieldErrors<TaskFormValues>>({});
  const [conflict, setConflict] = useState<TaskFormSubmit | null>(null);

  const save = async (payload: TaskFormSubmit, rowVersion: string) => {
    setSubmitting(true);
    setApiError(null);
    setServerErrors({});
    try {
      await tasksApi.update(id, { ...payload, rowVersion });
      router.push(paths.task(id));
    } catch (err) {
      const apiErr = toApiError(err);
      if (apiErr.status === 409) {
        setConflict(payload); // keep the user's edits so they can decide what to do
      } else {
        setApiError(apiErr.message);
        setServerErrors(mapTaskFieldErrors(apiErr.fieldErrors));
      }
      setSubmitting(false);
    }
  };

  /** Discard my edits and show the latest saved version. */
  const loadLatest = async () => {
    try {
      setLatest(await tasksApi.get(id));
      setConflict(null);
      setFormKey((k) => k + 1);
    } catch (err) {
      setApiError(toApiError(err).message);
    }
  };

  /** Re-apply my edits on top of the latest version (explicit overwrite). */
  const overwrite = async () => {
    if (!conflict) return;
    try {
      const fresh = await tasksApi.get(id);
      setLatest(fresh);
      const pending = conflict;
      setConflict(null);
      await save(pending, fresh.rowVersion);
    } catch (err) {
      setApiError(toApiError(err).message);
    }
  };

  if (loading && !task) return <p className="muted">Loading…</p>;
  if (error && !task) {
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
      <h1>Edit task</h1>
      {conflict && (
        <Alert kind="warning">
          <p style={{ marginTop: 0 }}>
            This task was changed by someone else after you opened it. Your changes were not saved.
          </p>
          <div className="row">
            <button onClick={() => void loadLatest()}>Load latest version</button>
            <button className="danger" onClick={() => void overwrite()}>
              Overwrite with my changes
            </button>
          </div>
        </Alert>
      )}
      {apiError && <Alert>{apiError}</Alert>}
      <TaskForm
        key={formKey}
        mode="edit"
        initialValues={toFormValues(task)}
        serverErrors={serverErrors}
        submitting={submitting}
        onSubmit={(payload) => save(payload, task.rowVersion)}
        onCancel={() => router.push(paths.task(id))}
      />
    </>
  );
}
