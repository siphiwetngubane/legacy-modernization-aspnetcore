import { ApiError } from '../api/client';

/**
 * Renders the API's problem-details response, including the correlation ID so a
 * failure on screen can be matched to the request in the service logs.
 */
export function ErrorNotice({ error, onRetry }: { error: ApiError; onRetry?: () => void }) {
  const lines = error.validationLines;

  return (
    <div className="notice notice--error">
      <div className="notice__title">{error.message}</div>
      {lines.length > 0 ? (
        <ul className="notice__body" style={{ margin: '0.25rem 0 0', paddingLeft: '1.1rem' }}>
          {lines.map((line) => (
            <li key={line}>{line}</li>
          ))}
        </ul>
      ) : (
        <div className="notice__body">{error.detail}</div>
      )}
      {(error.correlationId || onRetry) && (
        <div className="notice__meta row" style={{ gap: '0.75rem' }}>
          {error.correlationId && <span>trace {error.correlationId.slice(0, 12)}</span>}
          {onRetry && (
            <button type="button" className="btn btn--sm btn--ghost" onClick={onRetry}>
              Try again
            </button>
          )}
        </div>
      )}
    </div>
  );
}
