'use client';

import { Link } from '@/navigation';
import { usePathname } from '@/navigation';
import { useTheme } from '@/contexts/ThemeContext';
import { UserProfileMenu } from './UserProfileMenu';
import { LanguageSwitcher } from './LanguageSwitcher';
import { useTranslations } from 'next-intl';

interface AppLayoutProps {
  children: React.ReactNode;
}

export function AppLayout({ children }: AppLayoutProps) {
  const pathname = usePathname();
  const { themeConfig } = useTheme();
  const t = useTranslations();

  return (
    <div
      className="min-h-screen transition-colors duration-300"
      style={{ backgroundColor: themeConfig.colors.background }}
    >
      {/* Header */}
      <header className="bg-white shadow-sm border-b border-gray-200">
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-4">
          <div className="flex justify-between items-center">
            <div className="flex items-center gap-6">
              <Link href="/" className="flex items-center gap-3">
                <div
                  className="p-2 rounded-lg transition-all duration-300"
                  style={{
                    background: `linear-gradient(to bottom right, ${themeConfig.colors.gradientStart}, ${themeConfig.colors.gradientEnd})`,
                  }}
                >
                  <svg
                    className="w-8 h-8 text-white"
                    fill="none"
                    stroke="currentColor"
                    viewBox="0 0 24 24"
                  >
                    <path
                      strokeLinecap="round"
                      strokeLinejoin="round"
                      strokeWidth={2}
                      d="M16 11V7a4 4 0 00-8 0v4M5 9h14l1 12H4L5 9z"
                    />
                  </svg>
                </div>
                <div>
                  <h1 className="text-2xl font-bold text-gray-800">{t('common.appName')}</h1>
                  <p className="text-sm text-gray-600">{t('common.backOffice')}</p>
                </div>
              </Link>

              {/* Navigation */}
              <nav className="flex gap-2 ml-8">
                <Link
                  href="/"
                  className={`px-4 py-2 rounded-lg transition ${
                    pathname === '/'
                      ? 'text-white font-semibold shadow-md'
                      : 'text-gray-600 hover:bg-gray-100'
                  }`}
                  style={
                    pathname === '/'
                      ? {
                          background: `linear-gradient(to right, ${themeConfig.colors.gradientStart}, ${themeConfig.colors.gradientEnd})`,
                        }
                      : {}
                  }
                >
                  {t('navigation.dashboard')}
                </Link>
                <Link
                  href="/suppliers"
                  className={`px-4 py-2 rounded-lg transition ${
                    pathname?.startsWith('/suppliers')
                      ? 'text-white font-semibold shadow-md'
                      : 'text-gray-600 hover:bg-gray-100'
                  }`}
                  style={
                    pathname?.startsWith('/suppliers')
                      ? {
                          background: `linear-gradient(to right, ${themeConfig.colors.gradientStart}, ${themeConfig.colors.gradientEnd})`,
                        }
                      : {}
                  }
                >
                  {t('navigation.suppliers')}
                </Link>
                <Link
                  href="/products"
                  className={`px-4 py-2 rounded-lg transition ${
                    pathname?.startsWith('/products')
                      ? 'text-white font-semibold shadow-md'
                      : 'text-gray-600 hover:bg-gray-100'
                  }`}
                  style={
                    pathname?.startsWith('/products')
                      ? {
                          background: `linear-gradient(to right, ${themeConfig.colors.gradientStart}, ${themeConfig.colors.gradientEnd})`,
                        }
                      : {}
                  }
                >
                  {t('navigation.products')}
                </Link>
                <Link
                  href="/uoms"
                  className={`px-4 py-2 rounded-lg transition ${
                    pathname?.startsWith('/uoms')
                      ? 'text-white font-semibold shadow-md'
                      : 'text-gray-600 hover:bg-gray-100'
                  }`}
                  style={
                    pathname?.startsWith('/uoms')
                      ? {
                          background: `linear-gradient(to right, ${themeConfig.colors.gradientStart}, ${themeConfig.colors.gradientEnd})`,
                        }
                      : {}
                  }
                >
                  {t('navigation.uoms')}
                </Link>
              </nav>
            </div>

            {/* Language Switcher & User Profile Menu */}
            <div className="flex items-center gap-4">
              <LanguageSwitcher />
              <UserProfileMenu />
            </div>
          </div>
        </div>
      </header>

      {/* Main Content */}
      <main>{children}</main>
    </div>
  );
}
