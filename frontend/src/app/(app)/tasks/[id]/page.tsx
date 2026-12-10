import { TaskDetailView } from '@/views/TaskDetailView';

export default async function TaskPage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = await params;
  return <TaskDetailView id={id} />;
}
