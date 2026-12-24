import { createContext, useContext } from 'react';
import type { Campus, UserSession } from '../types';

export interface AuthContextValue {
  session: UserSession | null;
  initializing: boolean;
  startupError: string | null; // Lỗi khi tải lại phiên lúc mở trang
  retryStartup: () => void;
  campuses: Campus[];
  currentCampus: Campus | null;
  loginWithPassword: (username: string, password: string) => Promise<UserSession>;
  completePasswordChange: () => void;
  switchCampus: (campusId: string) => void;
  logout: () => void;
}

export const AuthContext = createContext<AuthContextValue | null>(null);

export function useAuth(): AuthContextValue {
  const ctx = useContext(AuthContext);
  if (!ctx) {
    throw new Error('useAuth phải được dùng bên trong AuthProvider');
  }
  return ctx;
}
