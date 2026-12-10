import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import { TaskForm } from './TaskForm';

const initial = { title: '', description: '', dueLocal: '2099-01-15T23:00', priority: 'Medium' as const, status: 'Pending' as const };

describe('TaskForm', () => {
  it('shows validation errors and does not submit an invalid form', async () => {
    const onSubmit = vi.fn();
    render(<TaskForm mode="create" initialValues={initial} submitting={false} onSubmit={onSubmit} onCancel={vi.fn()} />);

    await userEvent.click(screen.getByRole('button', { name: 'Create task' }));

    expect(screen.getByText('Title is required.')).toBeInTheDocument();
    expect(onSubmit).not.toHaveBeenCalled();
  });

  it('submits trimmed values with the due date converted to UTC', async () => {
    const onSubmit = vi.fn();
    render(<TaskForm mode="create" initialValues={initial} submitting={false} onSubmit={onSubmit} onCancel={vi.fn()} />);

    await userEvent.type(screen.getByLabelText('Title'), '  Plan sprint  ');
    await userEvent.selectOptions(screen.getByLabelText('Priority'), 'High');
    await userEvent.click(screen.getByRole('button', { name: 'Create task' }));

    expect(onSubmit).toHaveBeenCalledWith(
      {
        title: 'Plan sprint',
        description: null,
        dueDateUtc: '2099-01-16T04:00:00.000Z', // 23:00 New York = 04:00Z next day
        priority: 'High',
        status: 'Pending',
      },
      expect.anything(),
    );
  });

  it('shows server-side field errors', () => {
    render(
      <TaskForm
        mode="edit"
        initialValues={{ ...initial, title: 'x' }}
        serverErrors={{ status: 'Cannot change status from Completed to Pending.' }}
        submitting={false}
        onSubmit={vi.fn()}
        onCancel={vi.fn()}
      />,
    );
    expect(screen.getByText('Cannot change status from Completed to Pending.')).toBeInTheDocument();
  });
});
