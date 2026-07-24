import { useEffect, useState } from 'react';
import { ApiError } from '../api/client';
import { identityApi } from '../api/identity';
import { useAuth } from '../auth/AuthContext';
import { useAsync } from '../hooks/useAsync';
import { dateTime } from '../lib/format';
import { ErrorNotice } from '../components/ErrorNotice';
import { Loading } from '../components/Loading';
import { Pagination } from '../components/Pagination';
import type { Role } from '../types';

const ROLES: Role[] = ['Admin', 'Staff', 'Customer'];

export function AccountsPage() {
  const { user } = useAuth();
  const [search, setSearch] = useState('');
  const [applied, setApplied] = useState('');
  const [page, setPage] = useState(1);
  const [error, setError] = useState<ApiError | null>(null);
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    const timer = window.setTimeout(() => {
      setApplied(search.trim());
      setPage(1);
    }, 300);
    return () => window.clearTimeout(timer);
  }, [search]);

  const users = useAsync(
    (signal) => identityApi.listUsers({ search: applied || undefined, page, pageSize: 20 }),
    [applied, page],
  );

  const run = async (action: () => Promise<unknown>) => {
    setBusy(true);
    setError(null);
    try {
      await action();
      users.reload();
    } catch (caught) {
      setError(
        caught instanceof ApiError ? caught : new ApiError(0, 'The change failed', String(caught)),
      );
    } finally {
      setBusy(false);
    }
  };

  return (
    <>
      <div className="pagehead">
        <span className="eyebrow">Back office</span>
        <h1>Accounts</h1>
        <p className="pagehead__sub">
          Roles decide what each account can reach. Every service checks the role on the token
          itself, so a change here applies the next time the account signs in.
        </p>
      </div>

      <div className="toolbar">
        <label className="field toolbar__search">
          <span className="field__label">Search</span>
          <input
            className="input"
            type="search"
            value={search}
            placeholder="Name or email"
            onChange={(event) => setSearch(event.target.value)}
          />
        </label>
      </div>

      {error && <ErrorNotice error={error} />}
      {users.error && <ErrorNotice error={users.error} onRetry={users.reload} />}
      {users.loading && !users.data && <Loading />}

      {users.data && (
        <>
          <div className="table-wrap">
            <table className="data">
              <thead>
                <tr>
                  <th>Name</th>
                  <th>Email</th>
                  <th>Role</th>
                  <th>Last signed in</th>
                  <th>State</th>
                  <th />
                </tr>
              </thead>
              <tbody>
                {users.data.items.map((account) => {
                  const isSelf = account.id === user?.id;
                  return (
                    <tr key={account.id}>
                      <td>{account.fullName}</td>
                      <td className="mono">{account.email}</td>
                      <td>
                        <select
                          className="select"
                          style={{ width: 'auto' }}
                          value={account.role}
                          disabled={busy || isSelf}
                          onChange={(event) =>
                            void run(() =>
                              identityApi.changeRole(account.id, event.target.value as Role),
                            )
                          }
                        >
                          {ROLES.map((role) => (
                            <option key={role} value={role}>
                              {role}
                            </option>
                          ))}
                        </select>
                      </td>
                      <td className="mono muted">
                        {account.lastLoginUtc ? dateTime(account.lastLoginUtc) : 'never'}
                      </td>
                      <td>
                        {account.isActive ? (
                          <span className="pill pill--ok">Active</span>
                        ) : (
                          <span className="pill pill--neutral">Deactivated</span>
                        )}
                      </td>
                      <td className="num">
                        {account.isActive && !isSelf && (
                          <button
                            type="button"
                            className="btn btn--sm btn--danger"
                            disabled={busy}
                            onClick={() => void run(() => identityApi.deactivate(account.id))}
                          >
                            Deactivate
                          </button>
                        )}
                        {isSelf && <span className="mono muted">you</span>}
                      </td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </div>

          <Pagination
            page={users.data.page}
            totalPages={users.data.totalPages}
            totalCount={users.data.totalCount}
            noun="accounts"
            onChange={setPage}
          />
        </>
      )}
    </>
  );
}
