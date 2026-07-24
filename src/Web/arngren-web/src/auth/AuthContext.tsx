import { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react';
import type { ReactNode } from 'react';
import { configureAuth } from '../api/client';
import { identityApi } from '../api/identity';
import type { AuthResponse, Role, UserResponse } from '../types';

const TOKEN_KEY = 'arngren.token';
const USER_KEY = 'arngren.user';

interface AuthState {
  user: UserResponse | null;
  token: string | null;
  ready: boolean;
  signIn: (email: string, password: string) => Promise<UserResponse>;
  signUp: (email: string, fullName: string, password: string) => Promise<UserResponse>;
  signOut: () => void;
  hasRole: (...roles: Role[]) => boolean;
}

const AuthContext = createContext<AuthState | null>(null);

/** Reads the exp claim without verifying the signature — that is the API's job. */
function isExpired(token: string): boolean {
  try {
    const payload = JSON.parse(atob(token.split('.')[1])) as { exp?: number };
    if (!payload.exp) return false;
    return payload.exp * 1000 <= Date.now();
  } catch {
    return true;
  }
}

function readStoredToken(): string | null {
  const token = localStorage.getItem(TOKEN_KEY);
  if (!token) return null;
  if (isExpired(token)) {
    localStorage.removeItem(TOKEN_KEY);
    localStorage.removeItem(USER_KEY);
    return null;
  }
  return token;
}

function readStoredUser(): UserResponse | null {
  const raw = localStorage.getItem(USER_KEY);
  if (!raw) return null;
  try {
    return JSON.parse(raw) as UserResponse;
  } catch {
    return null;
  }
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const [token, setToken] = useState<string | null>(() => readStoredToken());
  const [user, setUser] = useState<UserResponse | null>(() =>
    readStoredToken() ? readStoredUser() : null,
  );
  const [ready, setReady] = useState(false);

  const signOut = useCallback(() => {
    localStorage.removeItem(TOKEN_KEY);
    localStorage.removeItem(USER_KEY);
    setToken(null);
    setUser(null);
  }, []);

  // Hand the client a way to read the current token and to react to a 401.
  useEffect(() => {
    configureAuth(() => localStorage.getItem(TOKEN_KEY), signOut);
  }, [signOut]);

  // Confirm the stored token is still accepted by the API before trusting it.
  useEffect(() => {
    let cancelled = false;

    async function verify() {
      if (!token) {
        setReady(true);
        return;
      }
      try {
        const current = await identityApi.me();
        if (!cancelled) {
          setUser(current);
          localStorage.setItem(USER_KEY, JSON.stringify(current));
        }
      } catch {
        if (!cancelled) signOut();
      } finally {
        if (!cancelled) setReady(true);
      }
    }

    void verify();
    return () => {
      cancelled = true;
    };
    // Runs once on mount; the token is read fresh inside.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  const accept = useCallback((auth: AuthResponse) => {
    localStorage.setItem(TOKEN_KEY, auth.accessToken);
    localStorage.setItem(USER_KEY, JSON.stringify(auth.user));
    setToken(auth.accessToken);
    setUser(auth.user);
    return auth.user;
  }, []);

  const signIn = useCallback(
    async (email: string, password: string) => accept(await identityApi.login(email, password)),
    [accept],
  );

  const signUp = useCallback(
    async (email: string, fullName: string, password: string) =>
      accept(await identityApi.register(email, fullName, password)),
    [accept],
  );

  const hasRole = useCallback(
    (...roles: Role[]) => (user ? roles.includes(user.role) : false),
    [user],
  );

  const value = useMemo<AuthState>(
    () => ({ user, token, ready, signIn, signUp, signOut, hasRole }),
    [user, token, ready, signIn, signUp, signOut, hasRole],
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth(): AuthState {
  const context = useContext(AuthContext);
  if (!context) throw new Error('useAuth must be used inside AuthProvider.');
  return context;
}
