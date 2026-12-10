import type { TaskSummary } from '@/types/api';

const CARDS: { key: keyof TaskSummary; label: string }[] = [
  { key: 'total', label: 'Total' },
  { key: 'pending', label: 'Pending' },
  { key: 'inProgress', label: 'In Progress' },
  { key: 'completed', label: 'Completed' },
  { key: 'overdue', label: 'Overdue' },
];

export function SummaryCards({ summary }: { summary: TaskSummary }) {
  return (
    <div className="cards">
      {CARDS.map(({ key, label }) => (
        <div className="card" key={key}>
          <div className="muted">{label}</div>
          <div className={`value ${key === 'overdue' && summary.overdue > 0 ? 'overdue' : ''}`}>{summary[key]}</div>
        </div>
      ))}
    </div>
  );
}
