import { useState } from 'react';
import type { FormEvent } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { ApiError } from '../api/client';
import { useAuth } from '../auth/AuthContext';
import { ErrorNotice } from '../components/ErrorNotice';

export function RegisterPage() {
  const { signUp } = useAuth();
  const navigate = useNavigate();

  const [email, setEmail] = useState('');
  const [fullName, setFullName] = useState('');
  const [password, setPassword] = useState('');
  const [error, setError] = useState<ApiError | null>(null);
  const [busy, setBusy] = useState(false);

  const submit = async (event: FormEvent) => {
    event.preventDefault();
    setBusy(true);
    setError(null);
    try {
      await signUp(email, fullName, password);
      navigate('/', { replace: true });
    } catch (caught) {
      setError(
        caught instanceof ApiError
          ? caught
          : new ApiError(0, 'Could not create the account', String(caught)),
      );
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="form-narrow">
      <div className="pagehead">
        <span className="eyebrow">Account</span>
        <h1>Create an account</h1>
      </div>

      {error && <ErrorNotice error={error} />}

      <form onSubmit={submit} className="panel">
        <div className="panel__body">
          <label className="field">
            <span className="field__label">Full name</span>
            <input
              className="input"
              value={fullName}
              required
              maxLength={150}
              onChange={(event) => setFullName(event.target.value)}
            />
          </label>

          <label className="field">
            <span className="field__label">Email</span>
            <input
              className="input"
              type="email"
              value={email}
              required
              autoComplete="username"
              onChange={(event) => setEmail(event.target.value)}
            />
          </label>

          <label className="field">
            <span className="field__label">Password</span>
            <input
              className="input"
              type="password"
              value={password}
              required
              minLength={8}
              autoComplete="new-password"
              onChange={(event) => setPassword(event.target.value)}
            />
            <span className="field__hint">At least 8 characters.</span>
          </label>

          <button type="submit" className="btn btn--primary" style={{ width: '100%' }} disabled={busy}>
            {busy ? 'Creating…' : 'Create account'}
          </button>

          <p className="field__hint" style={{ marginTop: '0.9rem' }}>
            Already registered? <Link to="/sign-in">Sign in</Link>.
          </p>
        </div>
      </form>
    </div>
  );
}
