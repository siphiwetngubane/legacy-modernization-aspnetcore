import { Navigate, useLocation } from 'react-router-dom';
import type { ReactNode } from 'react';
import { useAuth } from './AuthContext';
import type { Role } from '../types';

interface Props {
  children: ReactNode;
  roles?: Role[];
}

/**
 * Client-side gating is a convenience, not a control — the services enforce the
 * same rules on every request. This only avoids showing a screen that would
 * immediately fail.
 */
export function ProtectedRoute({ children, roles }: Props) {
  const { user, ready } = useAuth();
  const location = useLocation();

  if (!ready) {
    return <div className="skeleton" style={{ height: '12rem' }} />;
  }

  if (!user) {
    return <Navigate to="/sign-in" replace state={{ from: location.pathname }} />;
  }

  if (roles && !roles.includes(user.role)) {
    return (
      <div className="notice notice--error">
        <div className="notice__title">This area needs a different role</div>
        <div className="notice__body">
          You are signed in as {user.role.toLowerCase()}. This screen is for{' '}
          {roles.join(' or ').toLowerCase()} accounts.
        </div>
      </div>
    );
  }

  return <>{children}</>;
}
