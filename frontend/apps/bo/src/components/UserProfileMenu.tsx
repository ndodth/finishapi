'use client';

import { useState } from 'react';
import { useRouter } from '@/navigation';
import { useAuth } from '@/contexts/AuthContext';
import { useTheme } from '@/contexts/ThemeContext';
import { useTranslations } from 'next-intl';

export function UserProfileMenu() {
  const router = useRouter();
  const { user, logout } = useAuth();
  const { themeConfig } = useTheme();
  const t = useTranslations();
  const [isOpen, setIsOpen] = useState(false);

  const handleLogout = async () => {
    await logout();
    router.push('/login');
  };

  return (
    <div className="relative">
      {/* Profile Button */}
      <button
        onClick={() => setIsOpen(!isOpen)}
        className="flex items-center gap-3 px-3 py-2 rounded-lg hover:bg-gray-50 transition"
      >
        <div className="text-right">
          <p className="text-sm font-medium text-gray-800">
            {user?.firstName} {user?.lastName}
          </p>
          <p className="text-xs text-gray-600">{user?.email}</p>
        </div>
        <div
          className="w-10 h-10 rounded-full flex items-center justify-center text-white font-semibold"
          style={{
            background: `linear-gradient(to bottom right, ${themeConfig.colors.gradientStart}, ${themeConfig.colors.gradientEnd})`,
          }}
        >
          {user?.firstName?.charAt(0)}
          {user?.lastName?.charAt(0)}
        </div>
        <svg
          className={`w-4 h-4 text-gray-500 transition-transform ${
            isOpen ? 'rotate-180' : ''
          }`}
          fill="none"
          stroke="currentColor"
          viewBox="0 0 24 24"
        >
          <path
            strokeLinecap="round"
            strokeLinejoin="round"
            strokeWidth={2}
            d="M19 9l-7 7-7-7"
          />
        </svg>
      </button>

      {/* Dropdown Menu */}
      {isOpen && (
        <>
          {/* Backdrop */}
          <div
            className="fixed inset-0 z-10"
            onClick={() => setIsOpen(false)}
          />

          {/* Menu Content */}
          <div className="absolute right-0 mt-2 w-64 bg-white rounded-xl shadow-2xl border border-gray-200 z-20 overflow-hidden">
            {/* User Info Header */}
            <div
              className="p-4 text-white"
              style={{
                background: `linear-gradient(to right, ${themeConfig.colors.gradientStart}, ${themeConfig.colors.gradientEnd})`,
              }}
            >
              <div className="flex items-center gap-3">
                <div
                  className="w-12 h-12 rounded-full flex items-center justify-center bg-white/20 font-semibold text-lg"
                >
                  {user?.firstName?.charAt(0)}
                  {user?.lastName?.charAt(0)}
                </div>
                <div>
                  <p className="font-semibold">
                    {user?.firstName} {user?.lastName}
                  </p>
                  <p className="text-sm text-white/90">{user?.email}</p>
                  {user?.roles && user.roles.length > 0 && (
                    <p className="text-xs text-white/75 mt-1">
                      {user.roles.map((r) => r.name).join(', ')}
                    </p>
                  )}
                </div>
              </div>
            </div>

            {/* Menu Actions */}
            <div className="p-2">
              <button
                onClick={() => {
                  setIsOpen(false);
                  router.push('/profile');
                }}
                className="w-full px-4 py-2 text-left rounded-lg hover:bg-gray-50 text-gray-700 font-medium transition flex items-center gap-2"
              >
                <svg
                  className="w-5 h-5"
                  fill="none"
                  stroke="currentColor"
                  viewBox="0 0 24 24"
                >
                  <path
                    strokeLinecap="round"
                    strokeLinejoin="round"
                    strokeWidth={2}
                    d="M16 7a4 4 0 11-8 0 4 4 0 018 0zM12 14a7 7 0 00-7 7h14a7 7 0 00-7-7z"
                  />
                </svg>
                {t('navigation.profile')}
              </button>
              <button
                onClick={handleLogout}
                className="w-full px-4 py-2 text-left rounded-lg hover:bg-red-50 text-red-600 font-medium transition flex items-center gap-2"
              >
                <svg
                  className="w-5 h-5"
                  fill="none"
                  stroke="currentColor"
                  viewBox="0 0 24 24"
                >
                  <path
                    strokeLinecap="round"
                    strokeLinejoin="round"
                    strokeWidth={2}
                    d="M17 16l4-4m0 0l-4-4m4 4H7m6 4v1a3 3 0 01-3 3H6a3 3 0 01-3-3V7a3 3 0 013-3h4a3 3 0 013 3v1"
                  />
                </svg>
                {t('auth.logout')}
              </button>
            </div>
          </div>
        </>
      )}
    </div>
  );
}
