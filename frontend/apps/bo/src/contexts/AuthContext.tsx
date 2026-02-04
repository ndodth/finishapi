'use client';

import React, { createContext, useContext, useState, useEffect } from 'react';
import { authApi } from '@/lib/auth-api';
import type { User, AuthContextType } from '@/types/auth';
import { useTheme } from '@/contexts/ThemeContext';
import { AppTheme } from '@/types/theme';

const AuthContext = createContext<AuthContextType | undefined>(undefined);

const TOKEN_KEY = 'pcf_access_token';
const REFRESH_TOKEN_KEY = 'pcf_refresh_token';
const USER_KEY = 'pcf_user';

export function AuthProvider({ children }: { children: React.ReactNode }) {
  const [user, setUser] = useState<User | null>(null);
  const [accessToken, setAccessToken] = useState<string | null>(null);
  const [refreshToken, setRefreshToken] = useState<string | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const { changeTheme } = useTheme();

  // Load saved auth state on mount
  useEffect(() => {
    const savedToken = localStorage.getItem(TOKEN_KEY);
    const savedRefreshToken = localStorage.getItem(REFRESH_TOKEN_KEY);
    const savedUser = localStorage.getItem(USER_KEY);

    if (savedToken && savedRefreshToken && savedUser) {
      setAccessToken(savedToken);
      setRefreshToken(savedRefreshToken);
      const parsedUser = JSON.parse(savedUser);
      setUser(parsedUser);

      // Set theme from saved user
      if (parsedUser.themePreference) {
        changeTheme(parsedUser.themePreference as AppTheme);
      }
    }

    setIsLoading(false);
  }, [changeTheme]);

  const login = async (loginKey: string, password: string) => {
    try {
      const response = await authApi.login(loginKey, password);

      if (response.success) {
        setAccessToken(response.accessToken);
        setRefreshToken(response.refreshToken);
        setUser(response.user);

        // Save to localStorage
        localStorage.setItem(TOKEN_KEY, response.accessToken);
        localStorage.setItem(REFRESH_TOKEN_KEY, response.refreshToken);
        localStorage.setItem(USER_KEY, JSON.stringify(response.user));

        // Set theme from user preference
        if (response.user.themePreference) {
          changeTheme(response.user.themePreference as AppTheme);
        }
      } else {
        throw new Error(response.message || 'Login failed');
      }
    } catch (error) {
      console.error('Login error:', error);
      throw error;
    }
  };

  const logout = async () => {
    try {
      if (user && refreshToken) {
        await authApi.logout(user.id, refreshToken);
      }
    } catch (error) {
      console.error('Logout error:', error);
    } finally {
      // Clear state regardless of API call result
      setUser(null);
      setAccessToken(null);
      setRefreshToken(null);
      localStorage.removeItem(TOKEN_KEY);
      localStorage.removeItem(REFRESH_TOKEN_KEY);
      localStorage.removeItem(USER_KEY);
    }
  };

  const refreshAccessToken = async () => {
    if (!refreshToken) {
      throw new Error('No refresh token available');
    }

    try {
      const response = await authApi.refreshToken(refreshToken);

      if (response.success) {
        setAccessToken(response.accessToken);
        setRefreshToken(response.refreshToken);
        localStorage.setItem(TOKEN_KEY, response.accessToken);
        localStorage.setItem(REFRESH_TOKEN_KEY, response.refreshToken);
      } else {
        // Refresh failed, logout user
        await logout();
        throw new Error('Session expired. Please login again.');
      }
    } catch (error) {
      await logout();
      throw error;
    }
  };

  const hasPermission = (resource: string, action: string): boolean => {
    if (!user) return false;

    // Check if user has the specific permission
    return user.permissions.some(
      (p) => p.resource === resource && p.action === action
    );
  };

  const hasRole = (roleCode: string): boolean => {
    if (!user) return false;

    // Check if user has the specific role
    return user.roles.some((r) => r.code === roleCode);
  };

  const value: AuthContextType = {
    user,
    accessToken,
    refreshToken,
    isAuthenticated: !!user && !!accessToken,
    isLoading,
    login,
    logout,
    refreshAccessToken,
    hasPermission,
    hasRole,
  };

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth() {
  const context = useContext(AuthContext);
  if (context === undefined) {
    throw new Error('useAuth must be used within an AuthProvider');
  }
  return context;
}
