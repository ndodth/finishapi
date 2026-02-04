'use client';

import { useState } from 'react';
import { useAuth } from '@/contexts/AuthContext';
import { useTheme } from '@/contexts/ThemeContext';
import { ProtectedRoute } from '@/components/ProtectedRoute';
import { AppLayout } from '@/components/AppLayout';
import { AppTheme } from '@/types/theme';
import { authApi } from '@/lib/auth-api';
import { useTranslations } from 'next-intl';

type TabType = 'profile' | 'password' | 'theme';

function ProfileContent() {
  const { user, accessToken } = useAuth();
  const { currentTheme, themeConfig, changeTheme, availableThemes } = useTheme();
  const t = useTranslations();
  const [activeTab, setActiveTab] = useState<TabType>('profile');
  const [isLoading, setIsLoading] = useState(false);
  const [message, setMessage] = useState<{ type: 'success' | 'error'; text: string } | null>(null);

  // Profile form state
  const [firstName, setFirstName] = useState(user?.firstName || '');
  const [lastName, setLastName] = useState(user?.lastName || '');
  const [phone, setPhone] = useState(user?.phone || '');
  const [email, setEmail] = useState(user?.email || '');

  // Password form state
  const [currentPassword, setCurrentPassword] = useState('');
  const [newPassword, setNewPassword] = useState('');
  const [confirmPassword, setConfirmPassword] = useState('');

  const handleProfileUpdate = async (e: React.FormEvent) => {
    e.preventDefault();
    setIsLoading(true);
    setMessage(null);

    try {
      const response = await authApi.updateProfile(
        user!.id,
        {
          firstName: firstName || null,
          lastName: lastName || null,
          phone: phone || null,
          email: email,
        },
        accessToken!
      );

      if (response.success) {
        setMessage({ type: 'success', text: response.message || t('profile.updateSuccess') });
        // TODO: Update user in AuthContext to reflect changes
      } else {
        setMessage({ type: 'error', text: response.message || t('profile.updateError') });
      }
    } catch (error) {
      setMessage({ type: 'error', text: t('profile.updateError') });
    } finally {
      setIsLoading(false);
    }
  };

  const handlePasswordChange = async (e: React.FormEvent) => {
    e.preventDefault();
    setIsLoading(true);
    setMessage(null);

    // Validate passwords match
    if (newPassword !== confirmPassword) {
      setMessage({ type: 'error', text: t('profile.password.mismatch') });
      setIsLoading(false);
      return;
    }

    // Validate password strength
    if (newPassword.length < 8) {
      setMessage({ type: 'error', text: t('profile.password.tooShort') });
      setIsLoading(false);
      return;
    }

    try {
      const response = await authApi.changePassword(
        user!.id,
        currentPassword,
        newPassword,
        confirmPassword,
        accessToken!
      );

      if (response.success) {
        setMessage({ type: 'success', text: response.message || t('profile.password.success') });
        setCurrentPassword('');
        setNewPassword('');
        setConfirmPassword('');
      } else {
        setMessage({ type: 'error', text: response.message || t('profile.password.error') });
      }
    } catch (error) {
      setMessage({ type: 'error', text: t('profile.password.error') });
    } finally {
      setIsLoading(false);
    }
  };

  const handleThemeChange = async (theme: AppTheme) => {
    if (!user || !accessToken) return;

    try {
      // Change theme immediately (optimistic update)
      changeTheme(theme);

      // Save to backend
      await authApi.updateTheme(user.id, theme, accessToken);

      // Update user object in localStorage to persist theme across language changes
      const savedUser = localStorage.getItem('pcf_user');
      if (savedUser) {
        const userObj = JSON.parse(savedUser);
        userObj.themePreference = theme;
        localStorage.setItem('pcf_user', JSON.stringify(userObj));
      }
    } catch (error) {
      console.error('Failed to save theme:', error);
      // Theme is already changed locally, so no need to revert
    }
  };

  const tabs = [
    { id: 'profile' as TabType, label: t('profile.tabs.profile'), icon: 'M16 7a4 4 0 11-8 0 4 4 0 018 0zM12 14a7 7 0 00-7 7h14a7 7 0 00-7-7z' },
    { id: 'password' as TabType, label: t('profile.tabs.password'), icon: 'M12 15v2m-6 4h12a2 2 0 002-2v-6a2 2 0 00-2-2H6a2 2 0 00-2 2v6a2 2 0 002 2zm10-10V7a4 4 0 00-8 0v4h8z' },
    { id: 'theme' as TabType, label: t('profile.tabs.theme'), icon: 'M7 21a4 4 0 01-4-4V5a2 2 0 012-2h4a2 2 0 012 2v12a4 4 0 01-4 4zm0 0h12a2 2 0 002-2v-4a2 2 0 00-2-2h-2.343M11 7.343l1.657-1.657a2 2 0 012.828 0l2.829 2.829a2 2 0 010 2.828l-8.486 8.485M7 17h.01' },
  ];

  return (
    <div className="p-8">
      <div className="max-w-4xl mx-auto">
        {/* Page Header */}
        <div className="mb-8">
          <h1 className="text-3xl font-bold text-gray-800 mb-2">{t('profile.title')}</h1>
          <p className="text-gray-600">{t('profile.subtitle')}</p>
        </div>

        {/* User Info Card */}
        <div
          className="mb-8 p-6 rounded-xl text-white"
          style={{
            background: `linear-gradient(to right, ${themeConfig.colors.gradientStart}, ${themeConfig.colors.gradientEnd})`,
          }}
        >
          <div className="flex items-center gap-4">
            <div className="w-20 h-20 rounded-full bg-white/20 flex items-center justify-center text-2xl font-bold">
              {user?.firstName?.charAt(0)}
              {user?.lastName?.charAt(0)}
            </div>
            <div>
              <h2 className="text-2xl font-bold">
                {user?.firstName} {user?.lastName}
              </h2>
              <p className="text-white/90">{user?.email}</p>
              {user?.roles && user.roles.length > 0 && (
                <div className="flex gap-2 mt-2">
                  {user.roles.map((role) => (
                    <span
                      key={role.id}
                      className="px-3 py-1 bg-white/20 rounded-full text-sm font-medium"
                    >
                      {role.name}
                    </span>
                  ))}
                </div>
              )}
            </div>
          </div>
        </div>

        {/* Tabs */}
        <div className="bg-white rounded-xl shadow-lg overflow-hidden">
          <div className="border-b border-gray-200">
            <div className="flex">
              {tabs.map((tab) => (
                <button
                  key={tab.id}
                  onClick={() => {
                    setActiveTab(tab.id);
                    setMessage(null);
                  }}
                  className={`flex-1 px-6 py-4 font-medium transition flex items-center justify-center gap-2 ${
                    activeTab === tab.id
                      ? 'border-b-2 text-gray-800'
                      : 'text-gray-600 hover:text-gray-800 hover:bg-gray-50'
                  }`}
                  style={{
                    borderColor: activeTab === tab.id ? themeConfig.colors.primary : 'transparent',
                    color: activeTab === tab.id ? themeConfig.colors.primary : undefined,
                  }}
                >
                  <svg className="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                    <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d={tab.icon} />
                  </svg>
                  {tab.label}
                </button>
              ))}
            </div>
          </div>

          <div className="p-6">
            {/* Message Display */}
            {message && (
              <div
                className={`mb-6 p-4 rounded-lg ${
                  message.type === 'success'
                    ? 'bg-green-50 text-green-800 border border-green-200'
                    : 'bg-red-50 text-red-800 border border-red-200'
                }`}
              >
                {message.text}
              </div>
            )}

            {/* Profile Information Tab */}
            {activeTab === 'profile' && (
              <form onSubmit={handleProfileUpdate} className="space-y-6">
                <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
                  <div>
                    <label className="block text-sm font-medium text-gray-700 mb-2">
                      {t('profile.info.firstName')}
                    </label>
                    <input
                      type="text"
                      value={firstName}
                      onChange={(e) => setFirstName(e.target.value)}
                      className="w-full px-4 py-2 border border-gray-300 rounded-lg focus:outline-none focus:ring-2"
                    />
                  </div>

                  <div>
                    <label className="block text-sm font-medium text-gray-700 mb-2">
                      {t('profile.info.lastName')}
                    </label>
                    <input
                      type="text"
                      value={lastName}
                      onChange={(e) => setLastName(e.target.value)}
                      className="w-full px-4 py-2 border border-gray-300 rounded-lg focus:outline-none focus:ring-2"
                    />
                  </div>

                  <div>
                    <label className="block text-sm font-medium text-gray-700 mb-2">
                      {t('profile.info.email')}
                    </label>
                    <input
                      type="email"
                      value={email}
                      onChange={(e) => setEmail(e.target.value)}
                      className="w-full px-4 py-2 border border-gray-300 rounded-lg focus:outline-none focus:ring-2"
                    />
                  </div>

                  <div>
                    <label className="block text-sm font-medium text-gray-700 mb-2">
                      {t('profile.info.phone')}
                    </label>
                    <input
                      type="tel"
                      value={phone}
                      onChange={(e) => setPhone(e.target.value)}
                      className="w-full px-4 py-2 border border-gray-300 rounded-lg focus:outline-none focus:ring-2"
                    />
                  </div>
                </div>

                <div className="flex justify-end">
                  <button
                    type="submit"
                    disabled={isLoading}
                    className="px-6 py-2 text-white rounded-lg font-medium transition hover:opacity-90 disabled:opacity-50"
                    style={{ backgroundColor: themeConfig.colors.primary }}
                  >
                    {isLoading ? t('profile.saving') : t('profile.saveChanges')}
                  </button>
                </div>
              </form>
            )}

            {/* Change Password Tab */}
            {activeTab === 'password' && (
              <form onSubmit={handlePasswordChange} className="space-y-6">
                <div className="space-y-4">
                  <div>
                    <label className="block text-sm font-medium text-gray-700 mb-2">
                      {t('profile.password.current')}
                    </label>
                    <input
                      type="password"
                      value={currentPassword}
                      onChange={(e) => setCurrentPassword(e.target.value)}
                      className="w-full px-4 py-2 border border-gray-300 rounded-lg focus:outline-none focus:ring-2"
                      required
                    />
                  </div>

                  <div>
                    <label className="block text-sm font-medium text-gray-700 mb-2">
                      {t('profile.password.new')}
                    </label>
                    <input
                      type="password"
                      value={newPassword}
                      onChange={(e) => setNewPassword(e.target.value)}
                      className="w-full px-4 py-2 border border-gray-300 rounded-lg focus:outline-none focus:ring-2"
                      required
                      minLength={8}
                    />
                    <p className="mt-1 text-sm text-gray-500">
                      {t('profile.password.requirements')}
                    </p>
                  </div>

                  <div>
                    <label className="block text-sm font-medium text-gray-700 mb-2">
                      {t('profile.password.confirm')}
                    </label>
                    <input
                      type="password"
                      value={confirmPassword}
                      onChange={(e) => setConfirmPassword(e.target.value)}
                      className="w-full px-4 py-2 border border-gray-300 rounded-lg focus:outline-none focus:ring-2"
                      required
                      minLength={8}
                    />
                  </div>
                </div>

                <div className="flex justify-end">
                  <button
                    type="submit"
                    disabled={isLoading}
                    className="px-6 py-2 text-white rounded-lg font-medium transition hover:opacity-90 disabled:opacity-50"
                    style={{ backgroundColor: themeConfig.colors.primary }}
                  >
                    {isLoading ? t('profile.password.changing') : t('profile.tabs.password')}
                  </button>
                </div>
              </form>
            )}

            {/* Theme Settings Tab */}
            {activeTab === 'theme' && (
              <div className="space-y-6">
                <p className="text-gray-600">
                  {t('profile.theme.description')}
                </p>

                <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                  {availableThemes.map((theme) => (
                    <button
                      key={theme.id}
                      onClick={() => handleThemeChange(theme.id)}
                      className={`p-4 rounded-xl border-2 transition hover:shadow-lg ${
                        currentTheme === theme.id
                          ? 'border-current shadow-lg'
                          : 'border-gray-200 hover:border-gray-300'
                      }`}
                      style={{
                        borderColor: currentTheme === theme.id ? theme.colors.primary : undefined,
                      }}
                    >
                      <div className="flex items-center gap-3 mb-3">
                        <div
                          className="w-12 h-12 rounded-lg"
                          style={{
                            background: `linear-gradient(to bottom right, ${theme.colors.gradientStart}, ${theme.colors.gradientEnd})`,
                          }}
                        />
                        <div className="text-left">
                          <p className="font-semibold text-gray-800">{theme.name}</p>
                          <p className="text-sm text-gray-600">{theme.description}</p>
                        </div>
                      </div>

                      {currentTheme === theme.id && (
                        <div className="flex items-center gap-2 text-sm font-medium" style={{ color: theme.colors.primary }}>
                          <svg className="w-5 h-5" fill="currentColor" viewBox="0 0 20 20">
                            <path
                              fillRule="evenodd"
                              d="M10 18a8 8 0 100-16 8 8 0 000 16zm3.707-9.293a1 1 0 00-1.414-1.414L9 10.586 7.707 9.293a1 1 0 00-1.414 1.414l2 2a1 1 0 001.414 0l4-4z"
                              clipRule="evenodd"
                            />
                          </svg>
                          {t('profile.theme.active')}
                        </div>
                      )}
                    </button>
                  ))}
                </div>
              </div>
            )}
          </div>
        </div>
      </div>
    </div>
  );
}

export default function ProfilePage() {
  return (
    <ProtectedRoute>
      <AppLayout>
        <ProfileContent />
      </AppLayout>
    </ProtectedRoute>
  );
}
