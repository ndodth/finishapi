import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../providers/language_provider.dart';
import '../providers/theme_provider.dart';
import '../../l10n/app_localizations.dart';

class LanguageSelector extends StatelessWidget {
  final bool isDarkBackground;
  final double iconSize;

  const LanguageSelector({
    super.key,
    this.isDarkBackground = false,
    this.iconSize = 24,
  });

  void _showLanguageDialog(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final languageProvider = Provider.of<LanguageProvider>(context, listen: false);

    showDialog(
      context: context,
      builder: (BuildContext dialogContext) {
        return AlertDialog(
          title: Text(l10n.changeLanguage),
          content: Column(
            mainAxisSize: MainAxisSize.min,
            children: languageProvider.supportedLanguages.map((language) {
              final locale = language['locale'] as Locale;
              final name = language['name'] as String;
              final flag = language['flag'] as String;
              final isSelected = languageProvider.currentLocale == locale;

              return ListTile(
                leading: Text(flag, style: const TextStyle(fontSize: 24)),
                title: Text(name),
                trailing: isSelected
                    ? Icon(Icons.check, color: Theme.of(context).primaryColor)
                    : null,
                selected: isSelected,
                onTap: () {
                  languageProvider.changeLanguage(locale);
                  Navigator.of(dialogContext).pop();

                  // Show feedback
                  ScaffoldMessenger.of(context).showSnackBar(
                    SnackBar(
                      content: Row(
                        children: [
                          Text(flag),
                          const SizedBox(width: 8),
                          Expanded(
                            child: Text(
                              'Language changed to $name',
                              style: const TextStyle(color: Colors.white),
                            ),
                          ),
                        ],
                      ),
                      backgroundColor: Provider.of<ThemeProvider>(context, listen: false).primaryColor,
                      duration: const Duration(seconds: 2),
                      behavior: SnackBarBehavior.floating,
                    ),
                  );
                },
              );
            }).toList(),
          ),
          actions: [
            TextButton(
              onPressed: () => Navigator.of(dialogContext).pop(),
              child: Text(l10n.cancel),
            ),
          ],
        );
      },
    );
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);

    return Consumer2<LanguageProvider, ThemeProvider>(
      builder: (context, languageProvider, themeProvider, child) {
        final iconColor = isDarkBackground ? Colors.white : Colors.white;
        final textColor = isDarkBackground ? Colors.white : Colors.white;
        final backgroundColor = isDarkBackground
            ? Colors.white.withValues(alpha: 0.2)
            : themeProvider.accentColor;

        return Container(
          decoration: BoxDecoration(
            color: backgroundColor,
            borderRadius: BorderRadius.circular(20),
          ),
          child: LayoutBuilder(
            builder: (context, constraints) {
              final isCompact = constraints.maxWidth < 100;

              if (isCompact) {
                // Compact version: just icon button
                return IconButton(
                  icon: Icon(
                    Icons.language,
                    color: iconColor,
                    size: iconSize,
                  ),
                  onPressed: () => _showLanguageDialog(context),
                  tooltip: l10n.changeLanguage,
                );
              } else {
                // Full version: flag + language name + icon
                return InkWell(
                  onTap: () => _showLanguageDialog(context),
                  borderRadius: BorderRadius.circular(20),
                  child: Padding(
                    padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 8),
                    child: Row(
                      mainAxisSize: MainAxisSize.min,
                      children: [
                        Text(
                          languageProvider.currentLanguageFlag,
                          style: const TextStyle(fontSize: 16),
                        ),
                        const SizedBox(width: 6),
                        Text(
                          languageProvider.currentLanguageName,
                          style: TextStyle(
                            color: textColor,
                            fontSize: 12,
                            fontWeight: FontWeight.w500,
                          ),
                        ),
                        const SizedBox(width: 4),
                        Icon(
                          Icons.keyboard_arrow_down,
                          color: iconColor,
                          size: 16,
                        ),
                      ],
                    ),
                  ),
                );
              }
            },
          ),
        );
      },
    );
  }
}