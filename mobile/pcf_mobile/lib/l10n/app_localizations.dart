import 'package:flutter/foundation.dart';
import 'package:flutter/widgets.dart';
import 'package:intl/intl.dart';
import 'app_localizations_en.dart';
import 'app_localizations_th.dart';

abstract class AppLocalizations {
  AppLocalizations(String locale) : localeName = Intl.canonicalizedLocale(locale);

  final String localeName;

  static AppLocalizations of(BuildContext context) {
    return Localizations.of<AppLocalizations>(context, AppLocalizations)!;
  }

  static const LocalizationsDelegate<AppLocalizations> delegate = _AppLocalizationsDelegate();

  static const List<LocalizationsDelegate<dynamic>> localizationsDelegates = <LocalizationsDelegate<dynamic>>[
    delegate,
  ];

  static const List<Locale> supportedLocales = <Locale>[
    Locale('en'),
    Locale('th'),
  ];

  // App Info
  String get appTitle => 'PCF Mobile';
  String get appSubtitle => 'ProcureFresh Mobile App';
  String get version => 'Version';

  // Common
  String get ok => 'OK';
  String get cancel => 'Cancel';
  String get retry => 'Retry';
  String get refresh => 'Refresh';
  String get loading => 'Loading...';
  String get error => 'Error';
  String get success => 'Success';
  String get warning => 'Warning';
  String get continue_ => 'Continue';
  String get enterApp => 'Enter App';

  // Health Check
  String get checkingServerStatus => 'Checking server status';
  String get serverStatus => 'Server Status';
  String get connectionFailed => 'Connection Failed';
  String get serverReady => 'Server Ready';
  String get serverDegraded => 'Server Degraded';
  String get serverUnavailable => 'Server Unavailable';
  String get checkAgain => 'Check Again';
  String get statusDetails => 'Status Details';
  String get overallStatus => 'Overall Status';
  String get checkTime => 'Check Time';
  String get responseTime => 'Response Time';

  // Home Screen
  String get welcomeMessage => 'Welcome to PCF Mobile';
  String get tapToContinue => 'Tap anywhere to continue';
  String get appDescription => 'Procurement management application';
  String get mainMenu => 'Main Menu';
  String get procurement => 'Procurement';
  String get createPurchaseRequest => 'Create Purchase Request';
  String get inventory => 'Inventory';
  String get checkStock => 'Check Stock';
  String get reports => 'Reports';
  String get viewReports => 'View Reports';
  String get settings => 'Settings';
  String get appSettings => 'App Settings';
  String get refreshStatus => 'Refresh Status';
  String get featureNotAvailable => 'This feature is not yet available';

  // Error Messages
  String get noInternetConnection => 'No internet connection';
  String get serverError => 'Server error';
  String get invalidDataFromServer => 'Invalid data from server';
  String get unexpectedError => 'Unexpected error';
  String get cannotCheckStatus => 'Cannot check server status';
  String get checkingError => 'Error checking status';

  // Detailed error descriptions
  String get connectionFailedDetails => 'Unable to connect to server. Please try again.';
  String get serverDegradedDetails => 'Server has issues. Please wait a moment and try again.';

  // UI Controls
  String get changeLanguage => 'Change Language';
  String get checkConnection => 'Check Connection';
}

class _AppLocalizationsDelegate extends LocalizationsDelegate<AppLocalizations> {
  const _AppLocalizationsDelegate();

  @override
  Future<AppLocalizations> load(Locale locale) {
    return SynchronousFuture<AppLocalizations>(lookupAppLocalizations(locale));
  }

  @override
  bool isSupported(Locale locale) => <String>['en', 'th'].contains(locale.languageCode);

  @override
  bool shouldReload(_AppLocalizationsDelegate old) => false;
}

AppLocalizations lookupAppLocalizations(Locale locale) {
  switch (locale.languageCode) {
    case 'th':
      return AppLocalizationsTh();
    case 'en':
    default:
      return AppLocalizationsEn();
  }
}