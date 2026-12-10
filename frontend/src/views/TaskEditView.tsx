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
  const { data: task, error, loading } = useApiQuery((signal) => tasksApi.get(id, signal), [id]);

  const [submitting, setSubmitting] = useState(false);
  const [apiError, setApiError] = useState<string | null>(null);
  const [serverErrors, setServerErrors] = useState<FieldErrors<TaskFormValues>>({});

  const save = async (payload: TaskFormSubmit, rowVersion: string) => {
    setSubmitting(true);
    setApiError(null);
    setServerErrors({});
    try {
      await tasksApi.update(id, { ...payload, rowVersion });
      router.push(paths.tasks);
    } catch (err) {
      const apiErr = toApiError(err);
      setApiError(apiErr.message);
      setServerErrors(mapTaskFieldErrors(apiErr.fieldErrors));
      setSubmitting(false);
    }
  };

  if (loading && !task) return <p>Loading...</p>;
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
      {apiError && <Alert>{apiError}</Alert>}
      <TaskForm
        mode="edit"
        initialValues={toFormValues(task)}
        serverErrors={serverErrors}
        submitting={submitting}
        onSubmit={(payload) => save(payload, task.rowVersion)}
        onCancel={() => router.push(paths.tasks)}
      />
    </>
  );
}
