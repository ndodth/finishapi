'use client';

import Link from 'next/link';
import { useTheme } from '@/contexts/ThemeContext';
import { ProtectedRoute } from '@/components/ProtectedRoute';
import { AppLayout } from '@/components/AppLayout';

function HomeContent() {
  const { themeConfig } = useTheme();

  return (
    <div className="p-8">
      <div className="max-w-7xl mx-auto">
        <div className="text-center mb-12">
          <h2 className="text-4xl font-bold text-gray-800 mb-4">
            Procurement Management System
          </h2>
          <p className="text-lg text-gray-600">
            Select a module to get started
          </p>
        </div>

        <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-6">
          {/* Suppliers Module */}
          <Link
            href="/suppliers"
            className="bg-white p-6 rounded-xl shadow-lg hover:shadow-xl transition border-2 border-transparent group"
            style={{
              borderColor: 'transparent',
            }}
            onMouseEnter={(e) => {
              e.currentTarget.style.borderColor = themeConfig.colors.primary;
            }}
            onMouseLeave={(e) => {
              e.currentTarget.style.borderColor = 'transparent';
            }}
          >
            <div className="flex items-center gap-4 mb-4">
              <div
                className="p-3 rounded-lg group-hover:scale-110 transition"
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
                    d="M19 21V5a2 2 0 00-2-2H7a2 2 0 00-2 2v16m14 0h2m-2 0h-5m-9 0H3m2 0h5M9 7h1m-1 4h1m4-4h1m-1 4h1m-5 10v-5a1 1 0 011-1h2a1 1 0 011 1v5m-4 0h4"
                  />
                </svg>
              </div>
              <div>
                <h3
                  className="text-xl font-semibold text-gray-800 transition"
                  style={{
                    color: 'inherit',
                  }}
                  onMouseEnter={(e) => {
                    e.currentTarget.style.color = themeConfig.colors.primary;
                  }}
                  onMouseLeave={(e) => {
                    e.currentTarget.style.color = 'inherit';
                  }}
                >
                  Suppliers
                </h3>
                <p className="text-sm text-gray-600">Manage suppliers and products</p>
              </div>
            </div>
          </Link>

          {/* Orders Module - Coming Soon */}
          <div className="bg-gray-100 p-6 rounded-xl shadow border-2 border-gray-200 opacity-60 cursor-not-allowed">
            <div className="flex items-center gap-4 mb-4">
              <div className="p-3 bg-gray-300 rounded-lg">
                <svg
                  className="w-8 h-8 text-gray-500"
                  fill="none"
                  stroke="currentColor"
                  viewBox="0 0 24 24"
                >
                  <path
                    strokeLinecap="round"
                    strokeLinejoin="round"
                    strokeWidth={2}
                    d="M9 5H7a2 2 0 00-2 2v12a2 2 0 002 2h10a2 2 0 002-2V7a2 2 0 00-2-2h-2M9 5a2 2 0 002 2h2a2 2 0 002-2M9 5a2 2 0 012-2h2a2 2 0 012 2"
                  />
                </svg>
              </div>
              <div>
                <h3 className="text-xl font-semibold text-gray-600">Orders</h3>
                <p className="text-sm text-gray-500">Coming soon</p>
              </div>
            </div>
          </div>

          {/* Inventory Module - Coming Soon */}
          <div className="bg-gray-100 p-6 rounded-xl shadow border-2 border-gray-200 opacity-60 cursor-not-allowed">
            <div className="flex items-center gap-4 mb-4">
              <div className="p-3 bg-gray-300 rounded-lg">
                <svg
                  className="w-8 h-8 text-gray-500"
                  fill="none"
                  stroke="currentColor"
                  viewBox="0 0 24 24"
                >
                  <path
                    strokeLinecap="round"
                    strokeLinejoin="round"
                    strokeWidth={2}
                    d="M20 7l-8-4-8 4m16 0l-8 4m8-4v10l-8 4m0-10L4 7m8 4v10M4 7v10l8 4"
                  />
                </svg>
              </div>
              <div>
                <h3 className="text-xl font-semibold text-gray-600">Inventory</h3>
                <p className="text-sm text-gray-500">Coming soon</p>
              </div>
            </div>
          </div>

          {/* Reports Module - Coming Soon */}
          <div className="bg-gray-100 p-6 rounded-xl shadow border-2 border-gray-200 opacity-60 cursor-not-allowed">
            <div className="flex items-center gap-4 mb-4">
              <div className="p-3 bg-gray-300 rounded-lg">
                <svg
                  className="w-8 h-8 text-gray-500"
                  fill="none"
                  stroke="currentColor"
                  viewBox="0 0 24 24"
                >
                  <path
                    strokeLinecap="round"
                    strokeLinejoin="round"
                    strokeWidth={2}
                    d="M9 17v-2m3 2v-4m3 4v-6m2 10H7a2 2 0 01-2-2V5a2 2 0 012-2h5.586a1 1 0 01.707.293l5.414 5.414a1 1 0 01.293.707V19a2 2 0 01-2 2z"
                  />
                </svg>
              </div>
              <div>
                <h3 className="text-xl font-semibold text-gray-600">Reports</h3>
                <p className="text-sm text-gray-500">Coming soon</p>
              </div>
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}

export default function HomePage() {
  return (
    <ProtectedRoute>
      <AppLayout>
        <HomeContent />
      </AppLayout>
    </ProtectedRoute>
  );
}
