interface Props {
  page: number;
  totalPages: number;
  totalCount: number;
  onChange: (page: number) => void;
}

export function Pagination({ page, totalPages, totalCount, onChange }: Props) {
  if (totalCount === 0) return null;
  return (
    <div className="row" style={{ marginTop: 12 }}>
      <button disabled={page <= 1} onClick={() => onChange(page - 1)}>
        Previous
      </button>
      <span>
        Page {page} of {Math.max(totalPages, 1)} ({totalCount} tasks)
      </span>
      <button disabled={page >= totalPages} onClick={() => onChange(page + 1)}>
        Next
      </button>
    </div>
  );
}
