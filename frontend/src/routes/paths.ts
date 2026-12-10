export const paths = {
  login: '/login',
  register: '/register',
  dashboard: '/dashboard',
  tasks: '/tasks',
  newTask: '/tasks/new',
  task: (id: string) => `/tasks/${id}`,
  editTask: (id: string) => `/tasks/${id}/edit`,
};

/** Only allow same-origin relative paths to prevent open redirects. */
export function safeReturnTo(value: string | null): string {
  return value && value.startsWith('/') && !value.startsWith('//') ? value : paths.dashboard;
}
