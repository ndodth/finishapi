import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../providers/theme_provider.dart';
import '../../l10n/app_localizations.dart';

class ThemeSelector extends StatelessWidget {
  final bool isDarkBackground;
  final double iconSize;

  const ThemeSelector({
    super.key,
    this.isDarkBackground = false,
    this.iconSize = 24,
  });

  void _showThemeDialog(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final themeProvider = Provider.of<ThemeProvider>(context, listen: false);

    showDialog(
      context: context,
      builder: (BuildContext dialogContext) {
        return AlertDialog(
          title: Row(
            children: [
              Icon(
                Icons.palette,
                color: Theme.of(context).primaryColor,
                size: 24,
              ),
              const SizedBox(width: 8),
              const Text('Choose Theme'), // You can add to localization if needed
            ],
          ),
          content: SingleChildScrollView(
            child: Column(
              mainAxisSize: MainAxisSize.min,
              children: themeProvider.availableThemes.map((themeData) {
              final theme = themeData['theme'] as AppTheme;
              final name = themeData['name'] as String;
              final icon = themeData['icon'] as String;
              final description = themeData['description'] as String;
              final isSelected = themeProvider.currentTheme == theme;

              return Container(
                margin: const EdgeInsets.symmetric(vertical: 4),
                child: Material(
                  color: Colors.transparent,
                  child: InkWell(
                    borderRadius: BorderRadius.circular(12),
                    onTap: () {
                      themeProvider.changeTheme(theme);
                      Navigator.of(dialogContext).pop();

                      // Show feedback
                      ScaffoldMessenger.of(context).showSnackBar(
                        SnackBar(
                          content: Row(
                            children: [
                              Text(icon),
                              const SizedBox(width: 8),
                              Expanded(
                                child: Text(
                                  'Theme changed to $name',
                                  style: const TextStyle(color: Colors.white),
                                ),
                              ),
                            ],
                          ),
                          backgroundColor: _getThemeColor(theme),
                          duration: const Duration(seconds: 2),
                          behavior: SnackBarBehavior.floating,
                        ),
                      );
                    },
                    child: Container(
                      padding: const EdgeInsets.all(16),
                      decoration: BoxDecoration(
                        borderRadius: BorderRadius.circular(12),
                        border: Border.all(
                          color: isSelected
                              ? Theme.of(context).primaryColor
                              : Colors.grey.withValues(alpha: 0.3),
                          width: isSelected ? 2 : 1,
                        ),
                        color: isSelected
                            ? Theme.of(context).primaryColor.withValues(alpha: 0.1)
                            : null,
                      ),
                      child: Row(
                        children: [
                          // Theme color preview circle
                          Container(
                            width: 32,
                            height: 32,
                            decoration: BoxDecoration(
                              color: _getThemeColor(theme),
                              shape: BoxShape.circle,
                              border: Border.all(
                                color: Colors.grey.withValues(alpha: 0.3),
                                width: 1,
                              ),
                            ),
                            child: Center(
                              child: Text(
                                icon,
                                style: const TextStyle(fontSize: 16),
                              ),
                            ),
                          ),
                          const SizedBox(width: 16),
                          // Theme info
                          Expanded(
                            child: Column(
                              crossAxisAlignment: CrossAxisAlignment.start,
                              children: [
                                Text(
                                  name,
                                  style: TextStyle(
                                    fontSize: 16,
                                    fontWeight: FontWeight.bold,
                                    color: isSelected
                                        ? Theme.of(context).primaryColor
                                        : null,
                                  ),
                                ),
                                const SizedBox(height: 2),
                                Text(
                                  description,
                                  style: TextStyle(
                                    fontSize: 12,
                                    color: Colors.grey[600],
                                  ),
                                ),
                              ],
                            ),
                          ),
                          // Selected indicator
                          if (isSelected)
                            Icon(
                              Icons.check_circle,
                              color: Theme.of(context).primaryColor,
                              size: 20,
                            ),
                        ],
                      ),
                    ),
                  ),
                ),
              );
            }).toList(),
            ),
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

  Color _getThemeColor(AppTheme theme) {
    switch (theme) {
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

  @override
  Widget build(BuildContext context) {
    return Consumer<ThemeProvider>(
      builder: (context, themeProvider, child) {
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
              final isCompact = constraints.maxWidth < 120;

              if (isCompact) {
                // Compact version: just icon button
                return IconButton(
                  icon: Icon(
                    Icons.palette,
                    color: iconColor,
                    size: iconSize,
                  ),
                  onPressed: () => _showThemeDialog(context),
                  tooltip: 'Change Theme',
                );
              } else {
                // Full version: theme icon + name + palette icon
                return InkWell(
                  onTap: () => _showThemeDialog(context),
                  borderRadius: BorderRadius.circular(20),
                  child: Padding(
                    padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 8),
                    child: Row(
                      mainAxisSize: MainAxisSize.min,
                      children: [
                        Text(
                          themeProvider.currentThemeIcon,
                          style: const TextStyle(fontSize: 16),
                        ),
                        const SizedBox(width: 6),
                        Text(
                          themeProvider.currentThemeName,
                          style: TextStyle(
                            color: textColor,
                            fontSize: 12,
                            fontWeight: FontWeight.w500,
                          ),
                        ),
                        const SizedBox(width: 4),
                        Icon(
                          Icons.palette,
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