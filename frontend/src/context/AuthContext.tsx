import React, { useCallback, useEffect, useState } from 'react';
import { computeRolesForCampus, fetchCurrentUser, loginWithCredentials } from '../api/authApi';
import {
  ApiRequestError,
  getErrorText,
  getStoredToken,
  registerUnauthorizedHandler,
  setStoredToken,
} from '../api/client';
import type { Campus, UserSession } from '../types';
import { AuthContext } from './useAuth';

export const AuthProvider: React.FC<{ children: React.ReactNode }> = ({ children }) => {
  const [campuses, setCampuses] = useState<Campus[]>([]);
  const [initializing, setInitializing] = useState<boolean>(() => Boolean(getStoredToken()));
  const [startupError, setStartupError] = useState<string | null>(null);
  const [startupTry, setStartupTry] = useState(0);
  const [session, setSession] = useState<UserSession | null>(null);

  const logout = useCallback(() => {
    setSession(null);
    setStoredToken(null);
  }, []);

  useEffect(() => {
    registerUnauthorizedHandler(logout);
  }, [logout]);

  useEffect(() => {
    const token = getStoredToken();
    if (!token) return;

    let active = true;
    void fetchCurrentUser()
      .then((res) => {
        if (!active) return;
        setCampuses(res.campuses);
        setSession(res.session);
      })
      .catch((err: unknown) => {
        // Lỗi 401 thì bộ chặn trong client.ts đã đăng xuất. Lỗi khác thì giữ token để thử lại.
        if (!active || (err instanceof ApiRequestError && err.status === 401)) return;
        setStartupError(getErrorText(err));
      })
      .finally(() => {
        if (active) setInitializing(false);
      });

    return () => {
      active = false;
    };
  }, [startupTry]);

  const retryStartup = () => {
    setStartupError(null);
    setInitializing(true);
    setStartupTry((n) => n + 1);
  };

  const loginWithPassword = async (username: string, password: string) => {
    const res = await loginWithCredentials({ tenDangNhap: username, matKhau: password });
    setCampuses(res.campuses);
    setSession(res.session);
    return res.session;
  };

  const completePasswordChange = () => {
    setSession((prev) => (prev ? { ...prev, mustChangePassword: false } : prev));
  };

  const switchCampus = (campusId: string) => {
    setSession((prev) => {
      if (!prev || !prev.assignedCampusIds.includes(campusId)) return prev;
      // Quyền thay đổi theo vai trò của tài khoản tại cơ sở đang chọn
      return {
        ...prev,
        currentCampusId: campusId,
        roles: computeRolesForCampus(prev.campusRoles, campusId),
      };
    });
  };

  const currentCampus =
    campuses.find((c) => c.id === session?.currentCampusId) ??
    (session ? { id: session.currentCampusId, name: session.currentCampusId } : null);

  return (
    <AuthContext.Provider
      value={{
        session,
        initializing,
        startupError,
        retryStartup,
        campuses,
        currentCampus,
        loginWithPassword,
        completePasswordChange,
        switchCampus,
        logout,
      }}
    >
      {children}
    </AuthContext.Provider>
  );
};
