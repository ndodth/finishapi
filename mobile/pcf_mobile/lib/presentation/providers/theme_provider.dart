import 'package:flutter/material.dart';
import 'package:shared_preferences/shared_preferences.dart';

enum AppTheme {
  natural,
  earth,
  ocean,
  gojo,
}

class ThemeProvider extends ChangeNotifier {
  static const String _themeKey = 'selected_theme';

  AppTheme _currentTheme = AppTheme.gojo; // Default to GOJO

  AppTheme get currentTheme => _currentTheme;

  ThemeProvider() {
    _loadSavedTheme();
  }

  Future<void> _loadSavedTheme() async {
    try {
      final prefs = await SharedPreferences.getInstance();
      final savedTheme = prefs.getString(_themeKey);
      if (savedTheme != null) {
        _currentTheme = AppTheme.values.firstWhere(
          (theme) => theme.toString() == savedTheme,
          orElse: () => AppTheme.gojo,
        );
        notifyListeners();
      }
    } catch (e) {
      debugPrint('Error loading saved theme: $e');
    }
  }

  Future<void> changeTheme(AppTheme theme) async {
    if (_currentTheme == theme) return;

    _currentTheme = theme;
    notifyListeners();

    try {
      final prefs = await SharedPreferences.getInstance();
      await prefs.setString(_themeKey, theme.toString());
    } catch (e) {
      debugPrint('Error saving theme preference: $e');
    }
  }

  String get currentThemeName {
    switch (_currentTheme) {
      case AppTheme.natural:
        return 'Natural Fresh';
      case AppTheme.earth:
        return 'Earth Tone';
      case AppTheme.ocean:
        return 'Ocean Blue';
      case AppTheme.gojo:
        return 'GOJO';
    }
  }

  String get currentThemeIcon {
    switch (_currentTheme) {
      case AppTheme.natural:
        return '🌿';
      case AppTheme.earth:
        return '🌍';
      case AppTheme.ocean:
        return '🌊';
      case AppTheme.gojo:
        return '🌸';
    }
  }

  List<Map<String, dynamic>> get availableThemes => [
    {
      'theme': AppTheme.gojo,
      'name': 'GOJO',
      'icon': '🌸',
      'description': 'Intense mystical lavender theme',
    },
    {
      'theme': AppTheme.natural,
      'name': 'Natural Fresh',
      'icon': '🌿',
      'description': 'Fresh green theme inspired by nature',
    },
    {
      'theme': AppTheme.earth,
      'name': 'Earth Tone',
      'icon': '🌍',
      'description': 'Warm earth colors and natural tones',
    },
    {
      'theme': AppTheme.ocean,
      'name': 'Ocean Blue',
      'icon': '🌊',
      'description': 'Deep ocean and sea blue theme',
    },
  ];

  // Natural Fresh Theme (Current)
  static ThemeData get naturalTheme => ThemeData(
    primarySwatch: Colors.green,
    primaryColor: const Color(0xFF2E7D32), // Deep Forest Green
    scaffoldBackgroundColor: const Color(0xFFF1F8E9), // Light Green Background
    appBarTheme: const AppBarTheme(
      backgroundColor: Color(0xFF388E3C), // Fresh Green
      foregroundColor: Colors.white,
      elevation: 2,
    ),
    elevatedButtonTheme: ElevatedButtonThemeData(
      style: ElevatedButton.styleFrom(
        backgroundColor: const Color(0xFF4CAF50), // Natural Green
        foregroundColor: Colors.white,
        elevation: 2,
        padding: const EdgeInsets.symmetric(horizontal: 24, vertical: 12),
        shape: RoundedRectangleBorder(
          borderRadius: BorderRadius.circular(12),
        ),
      ),
    ),
    cardTheme: const CardThemeData(
      elevation: 3,
      color: Colors.white,
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.all(Radius.circular(16)),
      ),
    ),
    colorScheme: const ColorScheme.light(
      primary: Color(0xFF2E7D32), // Deep Forest Green
      secondary: Color(0xFF66BB6A), // Light Green
      tertiary: Color(0xFF81C784), // Soft Green
      surface: Colors.white,
      onPrimary: Colors.white,
      onSecondary: Colors.white,
      onSurface: Color(0xFF1B5E20), // Dark Green Text
    ),
    textTheme: const TextTheme(
      headlineLarge: TextStyle(color: Color(0xFF1B5E20), fontWeight: FontWeight.bold),
      headlineMedium: TextStyle(color: Color(0xFF1B5E20), fontWeight: FontWeight.bold),
      bodyLarge: TextStyle(color: Color(0xFF2E7D32)),
      bodyMedium: TextStyle(color: Color(0xFF2E7D32)),
    ),
    useMaterial3: true,
  );

  // Earth Tone Theme
  static ThemeData get earthTheme => ThemeData(
    primarySwatch: Colors.brown,
    primaryColor: const Color(0xFF5D4037), // Deep Brown
    scaffoldBackgroundColor: const Color(0xFFFFF8E1), // Light Amber Background
    appBarTheme: const AppBarTheme(
      backgroundColor: Color(0xFF6D4C41), // Medium Brown
      foregroundColor: Colors.white,
      elevation: 2,
    ),
    elevatedButtonTheme: ElevatedButtonThemeData(
      style: ElevatedButton.styleFrom(
        backgroundColor: const Color(0xFF8D6E63), // Light Brown
        foregroundColor: Colors.white,
        elevation: 2,
        padding: const EdgeInsets.symmetric(horizontal: 24, vertical: 12),
        shape: RoundedRectangleBorder(
          borderRadius: BorderRadius.circular(12),
        ),
      ),
    ),
    cardTheme: const CardThemeData(
      elevation: 3,
      color: Colors.white,
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.all(Radius.circular(16)),
      ),
    ),
    colorScheme: const ColorScheme.light(
      primary: Color(0xFF5D4037), // Deep Brown
      secondary: Color(0xFFA1887F), // Light Brown
      tertiary: Color(0xFFBCAAA4), // Soft Brown
      surface: Colors.white,
      onPrimary: Colors.white,
      onSecondary: Colors.white,
      onSurface: Color(0xFF3E2723), // Dark Brown Text
    ),
    textTheme: const TextTheme(
      headlineLarge: TextStyle(color: Color(0xFF3E2723), fontWeight: FontWeight.bold),
      headlineMedium: TextStyle(color: Color(0xFF3E2723), fontWeight: FontWeight.bold),
      bodyLarge: TextStyle(color: Color(0xFF5D4037)),
      bodyMedium: TextStyle(color: Color(0xFF5D4037)),
    ),
    useMaterial3: true,
  );

  // Ocean Blue Theme
  static ThemeData get oceanTheme => ThemeData(
    primarySwatch: Colors.blue,
    primaryColor: const Color(0xFF0277BD), // Deep Ocean Blue
    scaffoldBackgroundColor: const Color(0xFFE3F2FD), // Light Ocean Background
    appBarTheme: const AppBarTheme(
      backgroundColor: Color(0xFF0288D1), // Medium Ocean Blue
      foregroundColor: Colors.white,
      elevation: 2,
    ),
    elevatedButtonTheme: ElevatedButtonThemeData(
      style: ElevatedButton.styleFrom(
        backgroundColor: const Color(0xFF039BE5), // Bright Ocean Blue
        foregroundColor: Colors.white,
        elevation: 2,
        padding: const EdgeInsets.symmetric(horizontal: 24, vertical: 12),
        shape: RoundedRectangleBorder(
          borderRadius: BorderRadius.circular(12),
        ),
      ),
    ),
    cardTheme: const CardThemeData(
      elevation: 3,
      color: Colors.white,
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.all(Radius.circular(16)),
      ),
    ),
    colorScheme: const ColorScheme.light(
      primary: Color(0xFF0277BD), // Deep Ocean Blue
      secondary: Color(0xFF29B6F6), // Light Ocean Blue
      tertiary: Color(0xFF81D4FA), // Soft Ocean Blue
      surface: Colors.white,
      onPrimary: Colors.white,
      onSecondary: Colors.white,
      onSurface: Color(0xFF01579B), // Dark Ocean Blue Text
    ),
    textTheme: const TextTheme(
      headlineLarge: TextStyle(color: Color(0xFF01579B), fontWeight: FontWeight.bold),
      headlineMedium: TextStyle(color: Color(0xFF01579B), fontWeight: FontWeight.bold),
      bodyLarge: TextStyle(color: Color(0xFF0277BD)),
      bodyMedium: TextStyle(color: Color(0xFF0277BD)),
    ),
    useMaterial3: true,
  );

  // GOJO Theme (Mystical Purple)
  static ThemeData get gojoTheme => ThemeData(
    primarySwatch: Colors.purple,
    primaryColor: const Color(0xFF6A4C93), // Deeper Lavender Purple
    scaffoldBackgroundColor: const Color(0xFFF0E8F5), // Richer Lavender Background
    appBarTheme: const AppBarTheme(
      backgroundColor: Color(0xFF7B68A8), // Deeper Medium Lavender
      foregroundColor: Colors.white,
      elevation: 2,
    ),
    elevatedButtonTheme: ElevatedButtonThemeData(
      style: ElevatedButton.styleFrom(
        backgroundColor: const Color(0xFF8A6EAB), // Richer Lavender
        foregroundColor: Colors.white,
        elevation: 2,
        padding: const EdgeInsets.symmetric(horizontal: 24, vertical: 12),
        shape: RoundedRectangleBorder(
          borderRadius: BorderRadius.circular(12),
        ),
      ),
    ),
    cardTheme: const CardThemeData(
      elevation: 3,
      color: Colors.white,
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.all(Radius.circular(16)),
      ),
    ),
    colorScheme: const ColorScheme.light(
      primary: Color(0xFF6A4C93), // Deeper Lavender Purple
      secondary: Color(0xFF8A6EAB), // Medium Lavender
      tertiary: Color(0xFFB39DDB), // Light Lavender
      surface: Colors.white,
      onPrimary: Colors.white,
      onSecondary: Colors.white,
      onSurface: Color(0xFF3D2C5F), // Deeper Purple Text
    ),
    textTheme: const TextTheme(
      headlineLarge: TextStyle(color: Color(0xFF3D2C5F), fontWeight: FontWeight.bold),
      headlineMedium: TextStyle(color: Color(0xFF3D2C5F), fontWeight: FontWeight.bold),
      bodyLarge: TextStyle(color: Color(0xFF6A4C93)),
      bodyMedium: TextStyle(color: Color(0xFF6A4C93)),
    ),
    useMaterial3: true,
  );

  ThemeData get currentThemeData {
    switch (_currentTheme) {
      case AppTheme.natural:
        return naturalTheme;
      case AppTheme.earth:
        return earthTheme;
      case AppTheme.ocean:
        return oceanTheme;
      case AppTheme.gojo:
        return gojoTheme;
    }
  }

  // Helper methods for getting theme-specific colors
  Color get primaryColor {
    switch (_currentTheme) {
      case AppTheme.natural:
        return const Color(0xFF2E7D32);
      case AppTheme.earth:
        return const Color(0xFF5D4037);
      case AppTheme.ocean:
        return const Color(0xFF0277BD);
      case AppTheme.gojo:
        return const Color(0xFF6A4C93);
    }
  }

  Color get accentColor {
    switch (_currentTheme) {
      case AppTheme.natural:
        return const Color(0xFF4CAF50);
      case AppTheme.earth:
        return const Color(0xFF8D6E63);
      case AppTheme.ocean:
        return const Color(0xFF039BE5);
      case AppTheme.gojo:
        return const Color(0xFF8A6EAB);
    }
  }

  Color get gradientStartColor {
    switch (_currentTheme) {
      case AppTheme.natural:
        return const Color(0xFF388E3C);
      case AppTheme.earth:
        return const Color(0xFF6D4C41);
      case AppTheme.ocean:
        return const Color(0xFF0288D1);
      case AppTheme.gojo:
        return const Color(0xFF7B68A8);
    }
  }

  Color get gradientMiddleColor {
    switch (_currentTheme) {
      case AppTheme.natural:
        return const Color(0xFF2E7D32);
      case AppTheme.earth:
        return const Color(0xFF5D4037);
      case AppTheme.ocean:
        return const Color(0xFF0277BD);
      case AppTheme.gojo:
        return const Color(0xFF6A4C93);
    }
  }

  Color get gradientEndColor {
    switch (_currentTheme) {
      case AppTheme.natural:
        return const Color(0xFF1B5E20);
      case AppTheme.earth:
        return const Color(0xFF3E2723);
      case AppTheme.ocean:
        return const Color(0xFF01579B);
      case AppTheme.gojo:
        return const Color(0xFF4A148C);
    }
  }
}