import { useEffect, useState } from 'react';
import { NavLink, Link, Outlet, useNavigate } from 'react-router-dom';
import { pingGateway } from '../api/client';
import { useAuth } from '../auth/AuthContext';
import { useSheet } from '../cart/CartContext';

function GatewayProbe() {
  const [state, setState] = useState<'unknown' | 'up' | 'down'>('unknown');

  useEffect(() => {
    let active = true;

    const check = async () => {
      const ok = await pingGateway();
      if (active) setState(ok ? 'up' : 'down');
    };

    void check();
    const timer = window.setInterval(check, 20_000);

    return () => {
      active = false;
      window.clearInterval(timer);
    };
  }, []);

  const label =
    state === 'up' ? 'gateway online' : state === 'down' ? 'gateway unreachable' : 'checking gateway';

  return (
    <span className="statusbar__probe">
      <span
        className={`probe-dot${state === 'up' ? ' probe-dot--up' : ''}${
          state === 'down' ? ' probe-dot--down' : ''
        }`}
        aria-hidden="true"
      />
      {label}
    </span>
  );
}

export function Layout() {
  const { user, signOut, hasRole } = useAuth();
  const { count } = useSheet();
  const navigate = useNavigate();

  const linkClass = ({ isActive }: { isActive: boolean }) =>
    `nav__link${isActive ? ' nav__link--active' : ''}`;

  return (
    <div className="shell">
      <header className="masthead">
        <div className="masthead__inner">
          <Link to="/" className="wordmark">
            <span className="wordmark__block" aria-hidden="true" />
            Arngren
          </Link>

          <nav className="nav" aria-label="Main">
            <NavLink to="/" end className={linkClass}>
              Catalogue
            </NavLink>
            <NavLink to="/sheet" className={linkClass}>
              Order sheet
              {count > 0 && <span className="nav__count">{count}</span>}
            </NavLink>
            {user && (
              <NavLink to="/orders" className={linkClass}>
                My orders
              </NavLink>
            )}
            {hasRole('Staff', 'Admin') && (
              <>
                <NavLink to="/stock" className={linkClass}>
                  Stock
                </NavLink>
                <NavLink to="/products" className={linkClass}>
                  Products
                </NavLink>
              </>
            )}
            {hasRole('Admin') && (
              <NavLink to="/accounts" className={linkClass}>
                Accounts
              </NavLink>
            )}
          </nav>

          <div className="masthead__right">
            {user ? (
              <>
                <span className="identity">
                  <span className="identity__name">{user.fullName}</span>
                  <br />
                  <span className="identity__role">{user.role}</span>
                </span>
                <button
                  type="button"
                  className="btn btn--sm btn--ghost"
                  onClick={() => {
                    signOut();
                    navigate('/');
                  }}
                >
                  Sign out
                </button>
              </>
            ) : (
              <Link to="/sign-in" className="btn btn--sm">
                Sign in
              </Link>
            )}
          </div>
        </div>
      </header>

      <div className="statusbar">
        <div className="statusbar__inner">
          <GatewayProbe />
          <span>identity · catalog · inventory · ordering</span>
          <span style={{ marginLeft: 'auto' }}>NOK</span>
        </div>
      </div>

      <main className="main">
        <Outlet />
      </main>

      <footer className="footer">
        Arngren platform · four services behind one gateway · demo data
      </footer>
    </div>
  );
}
