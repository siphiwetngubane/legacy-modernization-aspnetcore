import { useState } from 'react';
import type { FormEvent } from 'react';
import { Link, useLocation, useNavigate } from 'react-router-dom';
import { ApiError } from '../api/client';
import { useAuth } from '../auth/AuthContext';
import { ErrorNotice } from '../components/ErrorNotice';

const DEMO = [
  { email: 'admin@arngren.no', password: 'Admin!23', role: 'Admin' },
  { email: 'warehouse@arngren.no', password: 'Staff!23', role: 'Staff' },
  { email: 'customer@example.com', password: 'Customer!23', role: 'Customer' },
];

export function SignInPage() {
  const { signIn } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();

  const [email, setEmail] = useState('admin@arngren.no');
  const [password, setPassword] = useState('Admin!23');
  const [error, setError] = useState<ApiError | null>(null);
  const [busy, setBusy] = useState(false);

  const returnTo = (location.state as { from?: string } | null)?.from ?? '/';

  const submit = async (event: FormEvent) => {
    event.preventDefault();
    setBusy(true);
    setError(null);
    try {
      await signIn(email, password);
      navigate(returnTo, { replace: true });
    } catch (caught) {
      setError(
        caught instanceof ApiError ? caught : new ApiError(0, 'Sign-in failed', String(caught)),
      );
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="form-narrow">
      <div className="pagehead">
        <span className="eyebrow">Account</span>
        <h1>Sign in</h1>
      </div>

      {error && <ErrorNotice error={error} />}

      <form onSubmit={submit} className="panel">
        <div className="panel__body">
          <label className="field">
            <span className="field__label">Email</span>
            <input
              className="input"
              type="email"
              value={email}
              autoComplete="username"
              required
              onChange={(event) => setEmail(event.target.value)}
            />
          </label>

          <label className="field">
            <span className="field__label">Password</span>
            <input
              className="input"
              type="password"
              value={password}
              autoComplete="current-password"
              required
              onChange={(event) => setPassword(event.target.value)}
            />
          </label>

          <button type="submit" className="btn btn--primary" style={{ width: '100%' }} disabled={busy}>
            {busy ? 'Signing in…' : 'Sign in'}
          </button>

          <p className="field__hint" style={{ marginTop: '0.9rem' }}>
            No account? <Link to="/register">Create one</Link>.
          </p>
        </div>
      </form>

      <div className="panel" style={{ marginTop: '1.25rem' }}>
        <div className="panel__head">
          <span className="eyebrow">Demo accounts</span>
        </div>
        <table className="data">
          <tbody>
            {DEMO.map((account) => (
              <tr key={account.email}>
                <td className="mono">{account.email}</td>
                <td className="mono muted">{account.role}</td>
                <td className="num">
                  <button
                    type="button"
                    className="btn btn--sm btn--ghost"
                    onClick={() => {
                      setEmail(account.email);
                      setPassword(account.password);
                    }}
                  >
                    Use
                  </button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
}
