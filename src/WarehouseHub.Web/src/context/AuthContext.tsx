import { createContext, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from 'react';
import { apiClient } from '../api/client';
import { clearStoredTokens, getStoredRefreshToken, getStoredToken, setStoredTokens } from '../utils/authStorage';
import { parseJwtPermissions, parseJwtUserName } from '../utils/jwt';

type AuthState = {
  accessToken: string;
  refreshToken: string;
  permissions: string[];
  userName: string;
};

type AuthContextType = {
  authState: AuthState | null;
  isReady: boolean;
  hasPermission: (code: string) => boolean;
  login: (accessToken: string, refreshToken: string) => void;
  logout: () => Promise<void>;
  logoutAll: () => Promise<void>;
};

const AuthContext = createContext<AuthContextType | undefined>(undefined);

function buildState(accessToken: string, refreshToken: string): AuthState {
  return {
    accessToken,
    refreshToken,
    permissions: parseJwtPermissions(accessToken),
    userName: parseJwtUserName(accessToken),
  };
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const [authState, setAuthState] = useState<AuthState | null>(null);
  const [isReady, setIsReady] = useState(false);

  useEffect(() => {
    const token = getStoredToken();
    const refresh = getStoredRefreshToken();
    if (token && refresh) {
      apiClient.defaults.headers.common.Authorization = `Bearer ${token}`;
      setAuthState(buildState(token, refresh));
    }
    setIsReady(true);
  }, []);

  const login = useCallback((accessToken: string, refreshToken: string) => {
    setStoredTokens(accessToken, refreshToken);
    apiClient.defaults.headers.common.Authorization = `Bearer ${accessToken}`;
    setAuthState(buildState(accessToken, refreshToken));
  }, []);

  const logout = useCallback(async () => {
    const refresh = getStoredRefreshToken();
    try {
      if (refresh && getStoredToken()) {
        await apiClient.post('/auth/logout', { refreshToken: refresh });
      }
    } catch {
      // ignore — clear local session regardless
    }
    clearStoredTokens();
    delete apiClient.defaults.headers.common.Authorization;
    setAuthState(null);
  }, []);

  const logoutAll = useCallback(async () => {
    try {
      await apiClient.post('/auth/logout-all');
    } catch {
      // clear local session even if API call fails
    }
    clearStoredTokens();
    delete apiClient.defaults.headers.common.Authorization;
    setAuthState(null);
    window.location.replace('/login');
  }, []);

  const hasPermission = useCallback(
    (code: string) => authState?.permissions.includes(code) ?? false,
    [authState],
  );

  const value = useMemo<AuthContextType>(
    () => ({ authState, isReady, hasPermission, login, logout, logoutAll }),
    [authState, isReady, hasPermission, login, logout, logoutAll],
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth(): AuthContextType {
  const context = useContext(AuthContext);
  if (!context) {
    throw new Error('useAuth must be used within AuthProvider.');
  }
  return context;
}
