'use client';

import Link from 'next/link';
import { tasksApi } from '@/api/tasksApi';
import { Alert } from '@/components/Alert';
import { SummaryCards } from '@/components/SummaryCards';
import { useApiQuery } from '@/hooks/useApiQuery';
import { paths } from '@/routes/paths';

export function DashboardView() {
  const { data, error, loading, reload } = useApiQuery((signal) => tasksApi.summary(signal), []);

  return (
    <>
      <h1>Dashboard</h1>
      {loading && !data && <p className="muted">Loading summary…</p>}
      {error && (
        <Alert>
          Could not load the summary: {error.message} <button onClick={reload}>Retry</button>
        </Alert>
      )}
      {data && <SummaryCards summary={data} />}
      <p>
        <Link href={paths.tasks}>View all tasks</Link> · <Link href={paths.newTask}>Create a task</Link>
      </p>
    </>
  );
}
