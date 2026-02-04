import 'package:flutter/material.dart';
import '../widgets/status_footer.dart';
import '../widgets/language_selector.dart';
import '../widgets/theme_selector.dart';
import '../../l10n/app_localizations.dart';

class HomeScreen extends StatefulWidget {
  const HomeScreen({super.key});

  @override
  State<HomeScreen> createState() => _HomeScreenState();
}

class _HomeScreenState extends State<HomeScreen> {
  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);

    return Scaffold(
      appBar: AppBar(
        leading: IconButton(
          icon: const Icon(Icons.arrow_back),
          onPressed: () {
            Navigator.of(context).pushReplacementNamed('/');
          },
          tooltip: MaterialLocalizations.of(context).backButtonTooltip,
        ),
        title: Text(l10n.appTitle),
        actions: [
          Container(
            margin: const EdgeInsets.only(right: 8),
            child: const ThemeSelector(
              isDarkBackground: false,
              iconSize: 20,
            ),
          ),
          Container(
            margin: const EdgeInsets.only(right: 16),
            child: const LanguageSelector(
              isDarkBackground: false,
              iconSize: 22,
            ),
          ),
        ],
      ),
      body: SingleChildScrollView(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            // Welcome Card
            Card(
              child: Padding(
                padding: const EdgeInsets.all(12),
                child: LayoutBuilder(
                  builder: (context, constraints) {
                    final isVeryNarrow = constraints.maxWidth < 200;
                    return Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        if (isVeryNarrow) ...[
                          // Stack layout for very narrow screens
                          Column(
                            children: [
                              Icon(
                                Icons.shopping_cart_outlined,
                                size: 24,
                                color: Theme.of(context).primaryColor,
                              ),
                              const SizedBox(height: 8),
                              Text(
                                l10n.welcomeMessage,
                                style: const TextStyle(
                                  fontSize: 14,
                                  fontWeight: FontWeight.bold,
                                ),
                                textAlign: TextAlign.center,
                                maxLines: 2,
                                overflow: TextOverflow.ellipsis,
                              ),
                            ],
                          ),
                        ] else ...[
                          // Normal row layout
                          Row(
                            children: [
                              Icon(
                                Icons.shopping_cart_outlined,
                                size: 24,
                                color: Theme.of(context).primaryColor,
                              ),
                              const SizedBox(width: 8),
                              Expanded(
                                child: Text(
                                  l10n.welcomeMessage,
                                  style: const TextStyle(
                                    fontSize: 16,
                                    fontWeight: FontWeight.bold,
                                  ),
                                  maxLines: 2,
                                  overflow: TextOverflow.ellipsis,
                                ),
                              ),
                            ],
                          ),
                        ],
                        const SizedBox(height: 8),
                        Text(
                          l10n.appDescription,
                          style: const TextStyle(
                            fontSize: 12,
                            color: Colors.grey,
                          ),
                          maxLines: 3,
                          overflow: TextOverflow.ellipsis,
                        ),
                      ],
                    );
                  },
                ),
              ),
            ),

            const SizedBox(height: 24),

            // Quick Actions
            Text(
              l10n.mainMenu,
              style: const TextStyle(
                fontSize: 16,
                fontWeight: FontWeight.bold,
              ),
              overflow: TextOverflow.ellipsis,
              maxLines: 1,
            ),
            const SizedBox(height: 12),

            LayoutBuilder(
              builder: (context, constraints) {
                // Calculate optimal number of columns based on screen width
                final screenWidth = constraints.maxWidth;
                final isVeryNarrow = screenWidth < 200;
                final minCardWidth = isVeryNarrow ? 120.0 : 140.0;
                final spacing = isVeryNarrow ? 8.0 : 12.0;
                int crossAxisCount = ((screenWidth + spacing) / (minCardWidth + spacing)).floor();
                crossAxisCount = crossAxisCount.clamp(1, 2); // Min 1, Max 2 columns

                return GridView.count(
                  shrinkWrap: true,
                  physics: const NeverScrollableScrollPhysics(),
                  crossAxisCount: crossAxisCount,
                  crossAxisSpacing: spacing,
                  mainAxisSpacing: spacing,
                  childAspectRatio: isVeryNarrow ? 0.9 : 0.85,
                  children: [
                _buildMenuCard(
                  icon: Icons.shopping_cart,
                  title: l10n.procurement,
                  subtitle: l10n.createPurchaseRequest,
                  onTap: () => _showNotImplemented(context),
                ),
                _buildMenuCard(
                  icon: Icons.inventory,
                  title: l10n.inventory,
                  subtitle: l10n.checkStock,
                  onTap: () => _showNotImplemented(context),
                ),
                _buildMenuCard(
                  icon: Icons.receipt_long,
                  title: l10n.reports,
                  subtitle: l10n.viewReports,
                  onTap: () => _showNotImplemented(context),
                ),
                _buildMenuCard(
                  icon: Icons.settings,
                  title: l10n.settings,
                  subtitle: l10n.appSettings,
                  onTap: () => _showNotImplemented(context),
                ),
                  ],
                );
              },
            ),
          ],
        ),
      ),
      bottomNavigationBar: const StatusFooter(),
    );
  }

  Widget _buildMenuCard({
    required IconData icon,
    required String title,
    required String subtitle,
    required VoidCallback onTap,
  }) {
    return Card(
      child: InkWell(
        onTap: onTap,
        borderRadius: BorderRadius.circular(12),
        child: LayoutBuilder(
          builder: (context, constraints) {
            final isVeryNarrow = constraints.maxWidth < 100;
            return Container(
              padding: EdgeInsets.all(isVeryNarrow ? 8 : 12),
              child: Column(
                mainAxisAlignment: MainAxisAlignment.center,
                mainAxisSize: MainAxisSize.min,
                children: [
                  Flexible(
                    flex: 2,
                    child: Icon(
                      icon,
                      size: isVeryNarrow ? 32 : 40,
                      color: Theme.of(context).primaryColor,
                    ),
                  ),
                  SizedBox(height: isVeryNarrow ? 4 : 8),
                  Flexible(
                    flex: 1,
                    child: Text(
                      title,
                      style: TextStyle(
                        fontSize: isVeryNarrow ? 12 : 14,
                        fontWeight: FontWeight.bold,
                      ),
                      textAlign: TextAlign.center,
                      maxLines: 1,
                      overflow: TextOverflow.ellipsis,
                    ),
                  ),
                  SizedBox(height: isVeryNarrow ? 1 : 2),
                  Flexible(
                    flex: 1,
                    child: Text(
                      subtitle,
                      style: TextStyle(
                        fontSize: isVeryNarrow ? 8 : 10,
                        color: Colors.grey,
                      ),
                      textAlign: TextAlign.center,
                      maxLines: isVeryNarrow ? 1 : 2,
                      overflow: TextOverflow.ellipsis,
                    ),
                  ),
                ],
              ),
            );
          },
        ),
      ),
    );
  }

  void _showNotImplemented(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    ScaffoldMessenger.of(context).showSnackBar(
      SnackBar(
        content: Text(l10n.featureNotAvailable),
        duration: const Duration(seconds: 2),
      ),
    );
  }
}