import { apiRequest } from './api-client';
import type { LoginRequest, LoginResponse } from '@/types/auth';

const API_BASE_URL = process.env.NEXT_PUBLIC_API_URL || 'http://localhost:5101';

interface LogoutRequest {
  userId: string;
  refreshToken: string;
}

interface LogoutResponse {
  success: boolean;
  message: string;
}

interface RefreshTokenRequest {
  refreshToken: string;
}

interface RefreshTokenResponse {
  success: boolean;
  message: string;
  accessToken: string;
  refreshToken: string;
  expiresIn: number;
}

export const authApi = {
  /**
   * Login user
   */
  login: async (loginKey: string, password: string): Promise<LoginResponse> => {
    const request: LoginRequest = { loginKey, password };
    return apiRequest<LoginResponse>('/api/auth/login', {
      method: 'POST',
      body: JSON.stringify(request),
    });
  },

  /**
   * Logout user
   */
  logout: async (userId: string, refreshToken: string): Promise<LogoutResponse> => {
    const request: LogoutRequest = { userId, refreshToken };
    return apiRequest<LogoutResponse>('/api/auth/logout', {
      method: 'POST',
      body: JSON.stringify(request),
    });
  },

  /**
   * Refresh access token
   */
  refreshToken: async (refreshToken: string): Promise<RefreshTokenResponse> => {
    const request: RefreshTokenRequest = { refreshToken };
    return apiRequest<RefreshTokenResponse>('/api/auth/refresh', {
      method: 'POST',
      body: JSON.stringify(request),
    });
  },

  /**
   * Get current user info
   */
  getCurrentUser: async (userId: string, accessToken: string) => {
    return apiRequest(`/api/auth/users/${userId}`, {
      headers: {
        Authorization: `Bearer ${accessToken}`,
      },
    });
  },

  /**
   * Check if user has permission
   */
  checkPermission: async (
    userId: string,
    resource: string,
    action: string,
    accessToken: string
  ): Promise<{ hasPermission: boolean }> => {
    return apiRequest('/api/auth/check-permission', {
      method: 'POST',
      headers: {
        Authorization: `Bearer ${accessToken}`,
      },
      body: JSON.stringify({ userId, resource, action }),
    });
  },

  /**
   * Update user theme preference
   */
  updateTheme: async (
    userId: string,
    themePreference: string,
    accessToken?: string
  ): Promise<{ success: boolean; message: string; themePreference: string }> => {
    return apiRequest(`/api/auth/users/${userId}/theme`, {
      method: 'PATCH',
      headers: accessToken ? {
        Authorization: `Bearer ${accessToken}`,
      } : {},
      body: JSON.stringify({ themePreference }),
    });
  },

  /**
   * Update user profile
   */
  updateProfile: async (
    userId: string,
    data: {
      firstName: string | null;
      lastName: string | null;
      phone: string | null;
      email: string;
    },
    accessToken?: string
  ): Promise<{
    success: boolean;
    message: string;
    user?: {
      id: string;
      username: string;
      email: string;
      firstName: string | null;
      lastName: string | null;
      phone: string | null;
    };
  }> => {
    return apiRequest(`/api/auth/users/${userId}/profile`, {
      method: 'PATCH',
      headers: accessToken
        ? {
            Authorization: `Bearer ${accessToken}`,
          }
        : {},
      body: JSON.stringify(data),
    });
  },

  /**
   * Change password
   */
  changePassword: async (
    userId: string,
    currentPassword: string,
    newPassword: string,
    confirmNewPassword: string,
    accessToken?: string
  ): Promise<{ success: boolean; message: string }> => {
    return apiRequest('/api/auth/change-password', {
      method: 'POST',
      headers: accessToken
        ? {
            Authorization: `Bearer ${accessToken}`,
          }
        : {},
      body: JSON.stringify({
        userId,
        currentPassword,
        newPassword,
        confirmNewPassword,
      }),
    });
  },
};
