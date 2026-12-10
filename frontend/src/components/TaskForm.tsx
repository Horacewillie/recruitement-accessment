'use client';

import { useState, type FormEvent } from 'react';
import { Field } from './Field';
import { statusLabel } from './labels';
import { localInputToUtcIso } from '@/lib/dates';
import { hasErrors, RULES, validateTask, type FieldErrors, type TaskFormValues } from '@/lib/validation';
import { TASK_PRIORITIES, TASK_STATUSES, type CreateTaskPayload, type TaskStatus } from '@/types/api';

export interface TaskFormSubmit extends CreateTaskPayload {
  status: TaskStatus;
}

interface Props {
  mode: 'create' | 'edit';
  initialValues: TaskFormValues;
  /** Errors returned by the API, keyed by form field. */
  serverErrors?: FieldErrors<TaskFormValues>;
  submitting: boolean;
  onSubmit: (payload: TaskFormSubmit, values: TaskFormValues) => void | Promise<void>;
  onCancel: () => void;
}

export function TaskForm({ mode, initialValues, serverErrors = {}, submitting, onSubmit, onCancel }: Props) {
  const [values, setValues] = useState<TaskFormValues>(initialValues);
  const [errors, setErrors] = useState<FieldErrors<TaskFormValues>>({});

  const set = <K extends keyof TaskFormValues>(key: K, value: TaskFormValues[K]) =>
    setValues((v) => ({ ...v, [key]: value }));

  const handleSubmit = (e: FormEvent) => {
    e.preventDefault();
    const validation = validateTask(values, {
      originalDueLocal: mode === 'edit' ? initialValues.dueLocal : undefined,
    });
    setErrors(validation);
    if (hasErrors(validation)) return;

    void onSubmit(
      {
        title: values.title.trim(),
        description: values.description.trim() || null,
        dueDateUtc: localInputToUtcIso(values.dueLocal),
        priority: values.priority,
        status: values.status,
      },
      values,
    );
  };

  const error = (key: keyof TaskFormValues) => errors[key] ?? serverErrors[key];

  return (
    <form className="stack" onSubmit={handleSubmit} noValidate>
      <Field label="Title" error={error('title')}>
        <input value={values.title} maxLength={RULES.titleMax} onChange={(e) => set('title', e.target.value)} />
      </Field>

      <Field label="Description" error={error('description')}>
        <textarea
          value={values.description}
          maxLength={RULES.descriptionMax}
          onChange={(e) => set('description', e.target.value)}
        />
      </Field>

      <Field label="Due date (your local time)" error={error('dueLocal')}>
        <input type="datetime-local" value={values.dueLocal} onChange={(e) => set('dueLocal', e.target.value)} />
      </Field>

      <Field label="Priority">
        <select
          value={values.priority}
          onChange={(e) => set('priority', e.target.value as TaskFormValues['priority'])}
        >
          {TASK_PRIORITIES.map((p) => (
            <option key={p} value={p}>
              {p}
            </option>
          ))}
        </select>
      </Field>

      {mode === 'edit' && (
        <Field label="Status" error={error('status')}>
          <select value={values.status} onChange={(e) => set('status', e.target.value as TaskStatus)}>
            {TASK_STATUSES.map((s) => (
              <option key={s} value={s}>
                {statusLabel[s]}
              </option>
            ))}
          </select>
        </Field>
      )}

      <div className="row">
        <button type="submit" className="primary" disabled={submitting}>
          {submitting ? 'Saving…' : mode === 'create' ? 'Create task' : 'Save changes'}
        </button>
        <button type="button" onClick={onCancel} disabled={submitting}>
          Cancel
        </button>
      </div>
    </form>
  );
}
