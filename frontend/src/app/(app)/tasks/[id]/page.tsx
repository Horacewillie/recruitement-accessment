import { TaskEditView } from '@/views/TaskEditView';

export default async function EditTaskPage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = await params;
  return <TaskEditView id={id} />;
}
