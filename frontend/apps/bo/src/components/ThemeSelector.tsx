'use client';

import { useState } from 'react';
import { useTheme } from '@/contexts/ThemeContext';
import { AppTheme } from '@/types/theme';

export function ThemeSelector() {
  const { currentTheme, themeConfig, changeTheme, availableThemes } = useTheme();
  const [isOpen, setIsOpen] = useState(false);

  return (
    <div className="relative">
      {/* Theme Button */}
      <button
        onClick={() => setIsOpen(!isOpen)}
        className="flex items-center gap-2 px-3 py-2 rounded-lg border border-gray-300 bg-white hover:bg-gray-50 transition"
        title="Change Theme"
      >
        <span className="text-xl">{themeConfig.icon}</span>
        <span className="text-sm font-medium text-gray-700 hidden md:inline">
          {themeConfig.name}
        </span>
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

      {/* Theme Dropdown */}
      {isOpen && (
        <>
          {/* Backdrop */}
          <div
            className="fixed inset-0 z-10"
            onClick={() => setIsOpen(false)}
          />

          {/* Dropdown Menu */}
          <div className="absolute right-0 mt-2 w-80 bg-white rounded-xl shadow-2xl border border-gray-200 z-20 overflow-hidden">
            <div className="p-4 bg-gradient-to-r from-gray-50 to-gray-100 border-b border-gray-200">
              <h3 className="font-semibold text-gray-800">Select Theme</h3>
              <p className="text-xs text-gray-600 mt-1">
                Choose your preferred color scheme
              </p>
            </div>

            <div className="p-2">
              {availableThemes.map((theme) => (
                <button
                  key={theme.id}
                  onClick={() => {
                    changeTheme(theme.id);
                    setIsOpen(false);
                  }}
                  className={`w-full p-3 rounded-lg text-left transition mb-1 ${
                    currentTheme === theme.id
                      ? 'bg-gradient-to-r shadow-md'
                      : 'hover:bg-gray-50'
                  }`}
                  style={
                    currentTheme === theme.id
                      ? {
                          backgroundImage: `linear-gradient(to right, ${theme.colors.gradientStart}, ${theme.colors.gradientEnd})`,
                          color: 'white',
                        }
                      : {}
                  }
                >
                  <div className="flex items-center gap-3">
                    <span className="text-2xl">{theme.icon}</span>
                    <div className="flex-1">
                      <div className="font-semibold flex items-center gap-2">
                        {theme.name}
                        {currentTheme === theme.id && (
                          <svg
                            className="w-4 h-4"
                            fill="currentColor"
                            viewBox="0 0 20 20"
                          >
                            <path
                              fillRule="evenodd"
                              d="M16.707 5.293a1 1 0 010 1.414l-8 8a1 1 0 01-1.414 0l-4-4a1 1 0 011.414-1.414L8 12.586l7.293-7.293a1 1 0 011.414 0z"
                              clipRule="evenodd"
                            />
                          </svg>
                        )}
                      </div>
                      <div
                        className={`text-xs mt-1 ${
                          currentTheme === theme.id
                            ? 'text-white/90'
                            : 'text-gray-600'
                        }`}
                      >
                        {theme.description}
                      </div>
                    </div>
                  </div>

                  {/* Color Preview */}
                  {currentTheme !== theme.id && (
                    <div className="flex gap-1 mt-2">
                      <div
                        className="h-2 flex-1 rounded"
                        style={{ backgroundColor: theme.colors.gradientStart }}
                      />
                      <div
                        className="h-2 flex-1 rounded"
                        style={{ backgroundColor: theme.colors.gradientMiddle }}
                      />
                      <div
                        className="h-2 flex-1 rounded"
                        style={{ backgroundColor: theme.colors.gradientEnd }}
                      />
                    </div>
                  )}
                </button>
              ))}
            </div>
          </div>
        </>
      )}
    </div>
  );
}
