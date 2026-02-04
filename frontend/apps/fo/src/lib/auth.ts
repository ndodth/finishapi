import type { LoginRequest, RegisterRequest, AuthResponse, RefreshTokenRequest } from '@/types/auth';

const API_BASE_URL = process.env.NEXT_PUBLIC_API_URL || 'http://localhost:5101';

class AuthService {
  private baseUrl = `${API_BASE_URL}/api/auth`;

  private async request<T>(endpoint: string, options?: RequestInit): Promise<T> {
    const response = await fetch(`${this.baseUrl}${endpoint}`, {
      headers: {
        'Content-Type': 'application/json',
        ...options?.headers,
      },
      ...options,
    });

    const data = await response.json();

    if (!response.ok) {
      throw new Error(data.message || 'An error occurred');
    }

    return data;
  }

  async login(credentials: LoginRequest): Promise<AuthResponse> {
    // Add browser info
    const enrichedCredentials = {
      ...credentials,
      ipAddress: credentials.ipAddress || '',
      userAgent: typeof window !== 'undefined' ? window.navigator.userAgent : '',
      deviceInfo: typeof window !== 'undefined' ? this.getDeviceInfo() : '',
    };

    const response = await this.request<AuthResponse>('/login', {
      method: 'POST',
      body: JSON.stringify(enrichedCredentials),
    });

    // Store tokens
    if (response.success && response.accessToken) {
      this.storeTokens(response.accessToken, response.refreshToken || '');
      if (response.user) {
        this.storeUser(response.user);
      }
    }

    return response;
  }

  async register(data: RegisterRequest): Promise<AuthResponse> {
    const response = await this.request<AuthResponse>('/register', {
      method: 'POST',
      body: JSON.stringify(data),
    });

    // Store tokens
    if (response.success && response.accessToken) {
      this.storeTokens(response.accessToken, response.refreshToken || '');
      if (response.user) {
        this.storeUser(response.user);
      }
    }

    return response;
  }

  async logout(): Promise<void> {
    const accessToken = this.getAccessToken();

    if (accessToken) {
      try {
        await this.request('/logout', {
          method: 'POST',
          headers: {
            Authorization: `Bearer ${accessToken}`,
          },
        });
      } catch (error) {
        console.error('Logout error:', error);
      }
    }

    this.clearAuth();
  }

  async refreshToken(): Promise<AuthResponse | null> {
    const refreshToken = this.getRefreshToken();

    if (!refreshToken) {
      return null;
    }

    try {
      const request: RefreshTokenRequest = {
        refreshToken,
        ipAddress: '',
        deviceInfo: this.getDeviceInfo(),
      };

      const response = await this.request<AuthResponse>('/refresh', {
        method: 'POST',
        body: JSON.stringify(request),
      });

      if (response.success && response.accessToken) {
        this.storeTokens(response.accessToken, response.refreshToken || refreshToken);
        if (response.user) {
          this.storeUser(response.user);
        }
      }

      return response;
    } catch (error) {
      this.clearAuth();
      return null;
    }
  }

  // Token management
  private storeTokens(accessToken: string, refreshToken: string): void {
    if (typeof window !== 'undefined') {
      localStorage.setItem('access_token', accessToken);
      localStorage.setItem('refresh_token', refreshToken);
    }
  }

  private storeUser(user: any): void {
    if (typeof window !== 'undefined') {
      localStorage.setItem('user', JSON.stringify(user));
    }
  }

  getAccessToken(): string | null {
    if (typeof window !== 'undefined') {
      return localStorage.getItem('access_token');
    }
    return null;
  }

  getRefreshToken(): string | null {
    if (typeof window !== 'undefined') {
      return localStorage.getItem('refresh_token');
    }
    return null;
  }

  getUser(): any | null {
    if (typeof window !== 'undefined') {
      const user = localStorage.getItem('user');
      return user ? JSON.parse(user) : null;
    }
    return null;
  }

  isAuthenticated(): boolean {
    return !!this.getAccessToken();
  }

  clearAuth(): void {
    if (typeof window !== 'undefined') {
      localStorage.removeItem('access_token');
      localStorage.removeItem('refresh_token');
      localStorage.removeItem('user');
    }
  }

  private getDeviceInfo(): string {
    if (typeof window === 'undefined') return '';

    const { userAgent } = window.navigator;
    const isMobile = /Mobile|Android|iPhone|iPad|iPod/i.test(userAgent);
    const platform = window.navigator.platform;

    return `${platform} - ${isMobile ? 'Mobile' : 'Desktop'}`;
  }
}

export const authService = new AuthService();
