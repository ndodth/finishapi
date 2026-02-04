import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../../l10n/app_localizations.dart';
import '../widgets/status_footer.dart';
import '../widgets/language_selector.dart';
import '../widgets/theme_selector.dart';
import '../providers/theme_provider.dart';
import '../../data/datasources/remote/health_service.dart';

class WelcomeScreen extends StatelessWidget {
  const WelcomeScreen({super.key});

  bool _isServerReady(HealthCheckResult? result) {
    if (result == null) return false;
    if (!result.isSuccess) return false;
    if (result.healthStatus?.isUnhealthy == true) return false;
    return true;
  }

  void _handleTap(BuildContext context) {
    final healthService = Provider.of<HealthService>(context, listen: false);
    final result = healthService.lastResult;
    final l10n = AppLocalizations.of(context);

    if (_isServerReady(result)) {
      Navigator.of(context).pushReplacementNamed('/home');
    } else {
      // Show message when server is not ready
      String message;
      if (result == null) {
        message = l10n.checkingServerStatus;
      } else if (!result.isSuccess) {
        message = l10n.connectionFailed;
      } else if (result.healthStatus?.isUnhealthy == true) {
        message = l10n.serverDegraded;
      } else {
        message = l10n.cannotCheckStatus;
      }

      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Row(
            children: [
              const Icon(Icons.warning_amber_rounded, color: Colors.white),
              const SizedBox(width: 12),
              Expanded(child: Text(message)),
            ],
          ),
          backgroundColor: Colors.orange,
          duration: const Duration(seconds: 3),
          behavior: SnackBarBehavior.floating,
        ),
      );
    }
  }

  void _refreshConnection(BuildContext context) {
    final healthService = Provider.of<HealthService>(context, listen: false);
    healthService.performHealthCheck();
  }


  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);

    return Scaffold(
      extendBodyBehindAppBar: true,
      appBar: AppBar(
        backgroundColor: Colors.transparent,
        elevation: 0,
        automaticallyImplyLeading: false,
        actions: [
          Container(
            margin: const EdgeInsets.only(right: 8),
            child: const ThemeSelector(
              isDarkBackground: true,
              iconSize: 20,
            ),
          ),
          Container(
            margin: const EdgeInsets.only(right: 16),
            child: const LanguageSelector(
              isDarkBackground: true,
              iconSize: 24,
            ),
          ),
        ],
      ),
      body: Consumer2<HealthService, ThemeProvider>(
        builder: (context, healthService, themeProvider, child) {
          final result = healthService.lastResult;
          final isReady = _isServerReady(result);

          return GestureDetector(
            onTap: () => _handleTap(context),
            child: Container(
              width: double.infinity,
              height: double.infinity,
              decoration: BoxDecoration(
                gradient: LinearGradient(
                  begin: Alignment.topCenter,
                  end: Alignment.bottomCenter,
                  colors: [
                    themeProvider.gradientStartColor,
                    themeProvider.gradientMiddleColor,
                    themeProvider.gradientEndColor,
                  ],
                  stops: const [0.0, 0.6, 1.0],
                ),
              ),
              child: SafeArea(
                child: SingleChildScrollView(
                  child: ConstrainedBox(
                    constraints: BoxConstraints(
                      minHeight: MediaQuery.of(context).size.height -
                                 MediaQuery.of(context).padding.top -
                                 MediaQuery.of(context).padding.bottom -
                                 80, // Account for status footer
                    ),
                    child: Column(
                      mainAxisAlignment: MainAxisAlignment.center,
                  children: [
                    // App Logo
                    Container(
                      width: 150,
                      height: 150,
                      decoration: BoxDecoration(
                        color: Colors.white,
                        borderRadius: BorderRadius.circular(75),
                        boxShadow: [
                          BoxShadow(
                            color: Colors.black.withValues(alpha: 0.2),
                            blurRadius: 15,
                            offset: const Offset(0, 8),
                          ),
                        ],
                      ),
                      child: Icon(
                        Icons.shopping_cart_outlined,
                        size: 80,
                        color: themeProvider.primaryColor,
                      ),
                    ),

                    const SizedBox(height: 40),

                    // App Title
                    Text(
                      l10n.appTitle,
                      style: const TextStyle(
                        fontSize: 36,
                        fontWeight: FontWeight.bold,
                        color: Colors.white,
                      ),
                      textAlign: TextAlign.center,
                    ),

                    const SizedBox(height: 16),

                    // App Subtitle
                    Text(
                      l10n.appSubtitle,
                      style: const TextStyle(
                        fontSize: 18,
                        color: Colors.white70,
                      ),
                      textAlign: TextAlign.center,
                    ),

                    const SizedBox(height: 60),

                    // Welcome Message
                    Container(
                      margin: const EdgeInsets.symmetric(horizontal: 40),
                      padding: const EdgeInsets.all(24),
                      decoration: BoxDecoration(
                        color: Colors.white.withValues(alpha: 0.1),
                        borderRadius: BorderRadius.circular(16),
                        border: Border.all(
                          color: Colors.white.withValues(alpha: 0.3),
                          width: 1,
                        ),
                      ),
                      child: Column(
                        children: [
                          // Status-dependent icon and message
                          if (result == null) ...[
                            SizedBox(
                              width: 48,
                              height: 48,
                              child: CircularProgressIndicator(
                                strokeWidth: 3,
                                valueColor: AlwaysStoppedAnimation<Color>(
                                  Colors.white.withValues(alpha: 0.8),
                                ),
                              ),
                            ),
                            const SizedBox(height: 16),
                            Text(
                              l10n.checkingServerStatus,
                              style: const TextStyle(
                                fontSize: 18,
                                color: Colors.white,
                                fontWeight: FontWeight.w500,
                              ),
                              textAlign: TextAlign.center,
                            ),
                            const SizedBox(height: 12),
                            Text(
                              l10n.loading,
                              style: const TextStyle(
                                fontSize: 14,
                                color: Colors.white70,
                              ),
                              textAlign: TextAlign.center,
                            ),
                          ] else if (!isReady) ...[
                            Icon(
                              Icons.warning_amber_rounded,
                              size: 48,
                              color: Colors.amber.withValues(alpha: 0.9),
                            ),
                            const SizedBox(height: 16),
                            Text(
                              !result.isSuccess
                                  ? l10n.connectionFailed
                                  : l10n.serverDegraded,
                              style: const TextStyle(
                                fontSize: 18,
                                color: Colors.white,
                                fontWeight: FontWeight.w500,
                              ),
                              textAlign: TextAlign.center,
                            ),
                            const SizedBox(height: 12),
                            Text(
                              !result.isSuccess
                                  ? l10n.connectionFailedDetails
                                  : l10n.serverDegradedDetails,
                              style: const TextStyle(
                                fontSize: 14,
                                color: Colors.white70,
                              ),
                              textAlign: TextAlign.center,
                            ),
                          ] else ...[
                            Icon(
                              Icons.touch_app,
                              size: 48,
                              color: Colors.white.withValues(alpha: 0.8),
                            ),
                            const SizedBox(height: 16),
                            Text(
                              l10n.welcomeMessage,
                              style: const TextStyle(
                                fontSize: 18,
                                color: Colors.white,
                                fontWeight: FontWeight.w500,
                              ),
                              textAlign: TextAlign.center,
                            ),
                            const SizedBox(height: 12),
                            Text(
                              l10n.tapToContinue,
                              style: const TextStyle(
                                fontSize: 14,
                                color: Colors.white70,
                              ),
                              textAlign: TextAlign.center,
                            ),
                          ],
                        ],
                      ),
                    ),

                    const SizedBox(height: 24),

                    // Connection check button (only show when there's an issue or when ready)
                    if (!isReady || result == null) ...[
                      ElevatedButton.icon(
                        onPressed: () => _refreshConnection(context),
                        icon: const Icon(Icons.refresh, size: 20),
                        label: Text(l10n.checkConnection),
                        style: ElevatedButton.styleFrom(
                          backgroundColor: Colors.white.withValues(alpha: 0.2),
                          foregroundColor: Colors.white,
                          elevation: 0,
                          side: BorderSide(
                            color: Colors.white.withValues(alpha: 0.3),
                            width: 1,
                          ),
                          padding: const EdgeInsets.symmetric(
                            horizontal: 24,
                            vertical: 12,
                          ),
                          shape: RoundedRectangleBorder(
                            borderRadius: BorderRadius.circular(25),
                          ),
                        ),
                      ),
                      const SizedBox(height: 16),
                    ],

                    const SizedBox(height: 40),

                    // Version Info
                    Text(
                      '${l10n.version} 1.0.0',
                      style: const TextStyle(
                        fontSize: 12,
                        color: Colors.white60,
                      ),
                      ),
                    ],
                  ),
                ),
              ),
            ),
            ),
          );
        },
      ),
      bottomNavigationBar: const StatusFooter(),
    );
  }
}