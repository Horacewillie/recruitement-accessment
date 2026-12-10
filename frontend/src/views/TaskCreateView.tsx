'use client';

import { useState } from 'react';
import { useRouter } from 'next/navigation';
import { tasksApi } from '@/api/tasksApi';
import { toApiError } from '@/api/errors';
import { Alert } from '@/components/Alert';
import { TaskForm, type TaskFormSubmit } from '@/components/TaskForm';
import { defaultDueInputValue } from '@/lib/dates';
import { type FieldErrors, type TaskFormValues } from '@/lib/validation';
import { paths } from '@/routes/paths';
import { mapTaskFieldErrors } from './taskFieldErrors';

export function TaskCreateView() {
  const router = useRouter();
  const [submitting, setSubmitting] = useState(false);
  const [apiError, setApiError] = useState<string | null>(null);
  const [serverErrors, setServerErrors] = useState<FieldErrors<TaskFormValues>>({});

  const handleSubmit = async ({ status: _status, ...payload }: TaskFormSubmit) => {
    setSubmitting(true);
    setApiError(null);
    try {
      const task = await tasksApi.create(payload);
      router.push(paths.task(task.id));
    } catch (err) {
      const apiErr = toApiError(err);
      setApiError(apiErr.message);
      setServerErrors(mapTaskFieldErrors(apiErr.fieldErrors));
      setSubmitting(false);
    }
  };

  return (
    <>
      <h1>New task</h1>
      {apiError && <Alert>{apiError}</Alert>}
      <TaskForm
        mode="create"
        initialValues={{ title: '', description: '', dueLocal: defaultDueInputValue(), priority: 'Medium', status: 'Pending' }}
        serverErrors={serverErrors}
        submitting={submitting}
        onSubmit={handleSubmit}
        onCancel={() => router.push(paths.tasks)}
      />
    </>
  );
}
