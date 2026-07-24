import { Link } from 'react-router-dom';
import { EmptyState } from '../components/EmptyState';

export function NotFoundPage() {
  return (
    <>
      <div className="pagehead">
        <span className="eyebrow">404</span>
        <h1>No such page</h1>
      </div>
      <EmptyState
        title="That address does not exist"
        body="The link may be out of date. The catalogue is the best place to start."
        action={
          <Link to="/" className="btn btn--primary">
            Go to the catalogue
          </Link>
        }
      />
    </>
  );
}
