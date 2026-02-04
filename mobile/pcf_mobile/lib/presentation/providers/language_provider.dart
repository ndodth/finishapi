import 'package:flutter/material.dart';
import 'package:shared_preferences/shared_preferences.dart';

class LanguageProvider extends ChangeNotifier {
  static const String _languageKey = 'selected_language';

  Locale _currentLocale = const Locale('en'); // Default to English

  Locale get currentLocale => _currentLocale;

  LanguageProvider() {
    _loadSavedLanguage();
  }

  Future<void> _loadSavedLanguage() async {
    try {
      final prefs = await SharedPreferences.getInstance();
      final savedLanguage = prefs.getString(_languageKey);
      if (savedLanguage != null) {
        _currentLocale = Locale(savedLanguage);
        notifyListeners();
      }
    } catch (e) {
      // If loading fails, keep default locale
      debugPrint('Error loading saved language: $e');
    }
  }

  Future<void> changeLanguage(Locale locale) async {
    if (_currentLocale == locale) return;

    _currentLocale = locale;
    notifyListeners();

    try {
      final prefs = await SharedPreferences.getInstance();
      await prefs.setString(_languageKey, locale.languageCode);
    } catch (e) {
      debugPrint('Error saving language preference: $e');
    }
  }

  String get currentLanguageName {
    switch (_currentLocale.languageCode) {
      case 'th':
        return 'ไทย';
      case 'en':
      default:
        return 'English';
    }
  }

  String get currentLanguageFlag {
    switch (_currentLocale.languageCode) {
      case 'th':
        return '🇹🇭';
      case 'en':
      default:
        return '🇺🇸';
    }
  }

  List<Map<String, dynamic>> get supportedLanguages => [
    {
      'locale': const Locale('en'),
      'name': 'English',
      'flag': '🇺🇸',
    },
    {
      'locale': const Locale('th'),
      'name': 'ไทย',
      'flag': '🇹🇭',
    },
  ];
}