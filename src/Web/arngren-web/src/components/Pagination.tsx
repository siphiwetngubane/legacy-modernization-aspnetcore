interface Props {
  page: number;
  totalPages: number;
  totalCount: number;
  noun: string;
  onChange: (page: number) => void;
}

export function Pagination({ page, totalPages, totalCount, noun, onChange }: Props) {
  if (totalCount === 0) return null;

  return (
    <div className="pager">
      <span>
        {totalCount} {noun}
        {totalPages > 1 && ` · page ${page} of ${totalPages}`}
      </span>
      {totalPages > 1 && (
        <span className="row" style={{ gap: '0.5rem' }}>
          <button
            type="button"
            className="btn btn--sm btn--ghost"
            disabled={page <= 1}
            onClick={() => onChange(page - 1)}
          >
            Previous
          </button>
          <button
            type="button"
            className="btn btn--sm btn--ghost"
            disabled={page >= totalPages}
            onClick={() => onChange(page + 1)}
          >
            Next
          </button>
        </span>
      )}
    </div>
  );
}
