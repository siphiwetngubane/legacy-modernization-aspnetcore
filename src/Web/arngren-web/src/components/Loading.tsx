export function Loading({ rows = 4, height = '3.25rem' }: { rows?: number; height?: string }) {
  return (
    <div style={{ display: 'grid', gap: '0.4rem' }}>
      {Array.from({ length: rows }, (_, index) => (
        <div key={index} className="skeleton" style={{ height }} />
      ))}
    </div>
  );
}
