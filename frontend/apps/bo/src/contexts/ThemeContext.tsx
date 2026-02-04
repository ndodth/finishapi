'use client';

import React, { createContext, useContext, useState, useEffect } from 'react';
import { AppTheme, THEME_CONFIGS, ThemeInfo } from '@/types/theme';

const THEME_STORAGE_KEY = 'pcf_selected_theme';

interface ThemeContextType {
  currentTheme: AppTheme;
  themeConfig: ThemeInfo;
  changeTheme: (theme: AppTheme) => void;
  availableThemes: ThemeInfo[];
}

const ThemeContext = createContext<ThemeContextType | undefined>(undefined);

export function ThemeProvider({ children }: { children: React.ReactNode }) {
  const [currentTheme, setCurrentTheme] = useState<AppTheme>(AppTheme.GOJO);

  // Load saved theme on mount
  useEffect(() => {
    const savedTheme = localStorage.getItem(THEME_STORAGE_KEY);
    if (savedTheme && Object.values(AppTheme).includes(savedTheme as AppTheme)) {
      setCurrentTheme(savedTheme as AppTheme);
    }
  }, []);

  // Apply theme CSS variables
  useEffect(() => {
    const theme = THEME_CONFIGS[currentTheme];
    const root = document.documentElement;

    // Set CSS custom properties
    root.style.setProperty('--color-primary', theme.colors.primary);
    root.style.setProperty('--color-primary-hover', theme.colors.primaryHover);
    root.style.setProperty('--color-secondary', theme.colors.secondary);
    root.style.setProperty('--color-accent', theme.colors.accent);
    root.style.setProperty('--color-background', theme.colors.background);
    root.style.setProperty('--color-background-light', theme.colors.backgroundLight);
    root.style.setProperty('--color-surface', theme.colors.surface);
    root.style.setProperty('--color-text-primary', theme.colors.textPrimary);
    root.style.setProperty('--color-text-secondary', theme.colors.textSecondary);
    root.style.setProperty('--color-gradient-start', theme.colors.gradientStart);
    root.style.setProperty('--color-gradient-middle', theme.colors.gradientMiddle);
    root.style.setProperty('--color-gradient-end', theme.colors.gradientEnd);
  }, [currentTheme]);

  const changeTheme = (theme: AppTheme) => {
    setCurrentTheme(theme);
    localStorage.setItem(THEME_STORAGE_KEY, theme);
  };

  const value: ThemeContextType = {
    currentTheme,
    themeConfig: THEME_CONFIGS[currentTheme],
    changeTheme,
    availableThemes: Object.values(THEME_CONFIGS),
  };

  return <ThemeContext.Provider value={value}>{children}</ThemeContext.Provider>;
}

export function useTheme() {
  const context = useContext(ThemeContext);
  if (context === undefined) {
    throw new Error('useTheme must be used within a ThemeProvider');
  }
  return context;
}
