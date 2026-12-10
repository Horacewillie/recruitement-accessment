export const paths = {
  login: '/login',
  register: '/register',
  tasks: '/tasks',
  newTask: '/tasks/new',
  editTask: (id: string) => `/tasks/${id}`,
};

export function safeReturnTo(value: string | null): string {
  return value && value.startsWith('/') && !value.startsWith('//') ? value : paths.tasks;
}
