// Theme types matching mobile app themes

export enum AppTheme {
  NATURAL = 'natural',
  EARTH = 'earth',
  OCEAN = 'ocean',
  GOJO = 'gojo',
}

export interface ThemeColors {
  primary: string;
  primaryHover: string;
  secondary: string;
  accent: string;
  background: string;
  backgroundLight: string;
  surface: string;
  textPrimary: string;
  textSecondary: string;
  gradientStart: string;
  gradientMiddle: string;
  gradientEnd: string;
}

export interface ThemeInfo {
  id: AppTheme;
  name: string;
  icon: string;
  description: string;
  colors: ThemeColors;
}

// Theme configurations matching mobile app
export const THEME_CONFIGS: Record<AppTheme, ThemeInfo> = {
  [AppTheme.GOJO]: {
    id: AppTheme.GOJO,
    name: 'GOJO',
    icon: '🌸',
    description: 'Intense mystical lavender theme',
    colors: {
      primary: '#6A4C93',        // Deeper Lavender Purple
      primaryHover: '#8A6EAB',   // Richer Lavender
      secondary: '#B39DDB',      // Light Lavender
      accent: '#8A6EAB',         // Medium Lavender
      background: '#F0E8F5',     // Richer Lavender Background
      backgroundLight: '#F8F4FB',
      surface: '#FFFFFF',
      textPrimary: '#3D2C5F',    // Deeper Purple Text
      textSecondary: '#6A4C93',
      gradientStart: '#7B68A8',  // Deeper Medium Lavender
      gradientMiddle: '#6A4C93',
      gradientEnd: '#4A148C',
    },
  },
  [AppTheme.NATURAL]: {
    id: AppTheme.NATURAL,
    name: 'Natural Fresh',
    icon: '🌿',
    description: 'Fresh green theme inspired by nature',
    colors: {
      primary: '#2E7D32',        // Deep Forest Green
      primaryHover: '#4CAF50',   // Natural Green
      secondary: '#81C784',      // Soft Green
      accent: '#66BB6A',         // Light Green
      background: '#F1F8E9',     // Light Green Background
      backgroundLight: '#F9FBE7',
      surface: '#FFFFFF',
      textPrimary: '#1B5E20',    // Dark Green Text
      textSecondary: '#2E7D32',
      gradientStart: '#388E3C',  // Fresh Green
      gradientMiddle: '#2E7D32',
      gradientEnd: '#1B5E20',
    },
  },
  [AppTheme.EARTH]: {
    id: AppTheme.EARTH,
    name: 'Earth Tone',
    icon: '🌍',
    description: 'Warm earth colors and natural tones',
    colors: {
      primary: '#5D4037',        // Deep Brown
      primaryHover: '#8D6E63',   // Light Brown
      secondary: '#BCAAA4',      // Soft Brown
      accent: '#A1887F',         // Light Brown
      background: '#FFF8E1',     // Light Amber Background
      backgroundLight: '#FFFBF0',
      surface: '#FFFFFF',
      textPrimary: '#3E2723',    // Dark Brown Text
      textSecondary: '#5D4037',
      gradientStart: '#6D4C41',  // Medium Brown
      gradientMiddle: '#5D4037',
      gradientEnd: '#3E2723',
    },
  },
  [AppTheme.OCEAN]: {
    id: AppTheme.OCEAN,
    name: 'Ocean Blue',
    icon: '🌊',
    description: 'Deep ocean and sea blue theme',
    colors: {
      primary: '#0277BD',        // Deep Ocean Blue
      primaryHover: '#039BE5',   // Bright Ocean Blue
      secondary: '#81D4FA',      // Soft Ocean Blue
      accent: '#29B6F6',         // Light Ocean Blue
      background: '#E3F2FD',     // Light Ocean Background
      backgroundLight: '#F1F8FE',
      surface: '#FFFFFF',
      textPrimary: '#01579B',    // Dark Ocean Blue Text
      textSecondary: '#0277BD',
      gradientStart: '#0288D1',  // Medium Ocean Blue
      gradientMiddle: '#0277BD',
      gradientEnd: '#01579B',
    },
  },
};
