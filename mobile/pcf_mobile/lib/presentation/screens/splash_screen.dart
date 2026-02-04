import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../../data/datasources/remote/health_service.dart';
import '../widgets/health_status_widget.dart';
import '../widgets/status_footer.dart';
import '../../l10n/app_localizations.dart';

class SplashScreen extends StatefulWidget {
  const SplashScreen({super.key});

  @override
  State<SplashScreen> createState() => _SplashScreenState();
}

class _SplashScreenState extends State<SplashScreen>
    with SingleTickerProviderStateMixin {
  late AnimationController _animationController;
  late Animation<double> _fadeAnimation;

  HealthCheckResult? _healthResult;
  bool _isLoading = true;

  @override
  void initState() {
    super.initState();

    _animationController = AnimationController(
      duration: const Duration(seconds: 2),
      vsync: this,
    );

    _fadeAnimation = Tween<double>(
      begin: 0.0,
      end: 1.0,
    ).animate(CurvedAnimation(
      parent: _animationController,
      curve: Curves.easeIn,
    ));

    _animationController.forward();

    // Start health check after animation
    Future.delayed(const Duration(seconds: 1), () {
      _performHealthCheck();
    });
  }

  @override
  void dispose() {
    _animationController.dispose();
    super.dispose();
  }

  Future<void> _performHealthCheck() async {
    final healthService = Provider.of<HealthService>(context, listen: false);

    final result = await healthService.performHealthCheck();

    setState(() {
      _healthResult = result;
      _isLoading = false;
    });

    // Auto navigate to home if healthy after 2 seconds
    if (result.isSuccess && result.healthStatus?.isHealthy == true) {
      Future.delayed(const Duration(seconds: 2), () {
        if (mounted) {
          Navigator.of(context).pushReplacementNamed('/home');
        }
      });
    }
  }

  void _retryHealthCheck() {
    setState(() {
      _isLoading = true;
      _healthResult = null;
    });
    _performHealthCheck();
  }

  void _navigateToHome() {
    Navigator.of(context).pushReplacementNamed('/home');
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);

    return Scaffold(
      body: Container(
        width: double.infinity,
        decoration: const BoxDecoration(
          gradient: LinearGradient(
            begin: Alignment.topCenter,
            end: Alignment.bottomCenter,
            colors: [
              Color(0xFF1976D2),
              Color(0xFF1565C0),
            ],
          ),
        ),
        child: SafeArea(
          child: SingleChildScrollView(
            child: ConstrainedBox(
              constraints: BoxConstraints(
                minHeight: MediaQuery.of(context).size.height -
                           MediaQuery.of(context).padding.top -
                           MediaQuery.of(context).padding.bottom,
              ),
              child: Column(
                mainAxisAlignment: MainAxisAlignment.spaceEvenly,
                children: [
              // App Logo and Title
              FadeTransition(
                opacity: _fadeAnimation,
                child: Column(
                  children: [
                    Container(
                      width: 120,
                      height: 120,
                      decoration: BoxDecoration(
                        color: Colors.white,
                        borderRadius: BorderRadius.circular(60),
                        boxShadow: [
                          BoxShadow(
                            color: Colors.black.withValues(alpha: 0.2),
                            blurRadius: 10,
                            offset: const Offset(0, 5),
                          ),
                        ],
                      ),
                      child: const Icon(
                        Icons.shopping_cart_outlined,
                        size: 60,
                        color: Color(0xFF1976D2),
                      ),
                    ),
                    const SizedBox(height: 24),
                    Text(
                      l10n.appTitle,
                      style: const TextStyle(
                        fontSize: 32,
                        fontWeight: FontWeight.bold,
                        color: Colors.white,
                      ),
                    ),
                    const SizedBox(height: 8),
                    Text(
                      l10n.appSubtitle,
                      style: const TextStyle(
                        fontSize: 16,
                        color: Colors.white70,
                      ),
                    ),
                  ],
                ),
              ),

              const SizedBox(height: 60),

              // Health Status Section
              Container(
                margin: const EdgeInsets.symmetric(horizontal: 32),
                padding: const EdgeInsets.all(24),
                decoration: BoxDecoration(
                  color: Colors.white,
                  borderRadius: BorderRadius.circular(16),
                  boxShadow: [
                    BoxShadow(
                      color: Colors.black.withValues(alpha: 0.1),
                      blurRadius: 10,
                      offset: const Offset(0, 5),
                    ),
                  ],
                ),
                child: Column(
                  children: [
                    Text(
                      l10n.checkingServerStatus,
                      style: const TextStyle(
                        fontSize: 18,
                        fontWeight: FontWeight.bold,
                        color: Color(0xFF333333),
                      ),
                    ),
                    const SizedBox(height: 20),

                    if (_isLoading) ...[
                      const CircularProgressIndicator(),
                      const SizedBox(height: 16),
                      Text(
                        l10n.loading,
                        style: const TextStyle(
                          fontSize: 14,
                          color: Color(0xFF666666),
                        ),
                      ),
                    ] else if (_healthResult != null) ...[
                      HealthStatusWidget(
                        result: _healthResult!,
                        showDetails: true,
                      ),
                      const SizedBox(height: 20),

                      Row(
                        children: [
                          if (!_healthResult!.isSuccess ||
                              _healthResult!.healthStatus?.isUnhealthy == true) ...[
                            Expanded(
                              child: ElevatedButton.icon(
                                onPressed: _retryHealthCheck,
                                icon: const Icon(Icons.refresh),
                                label: Text(l10n.checkAgain),
                                style: ElevatedButton.styleFrom(
                                  backgroundColor: Colors.orange,
                                ),
                              ),
                            ),
                            const SizedBox(width: 12),
                          ],

                          Expanded(
                            child: ElevatedButton.icon(
                              onPressed: _navigateToHome,
                              icon: const Icon(Icons.arrow_forward),
                              label: Text(
                                _healthResult!.isSuccess &&
                                _healthResult!.healthStatus?.isHealthy == true
                                  ? l10n.enterApp
                                  : l10n.continue_,
                              ),
                            ),
                          ),
                        ],
                      ),
                    ],
                  ],
                ),
              ),

              const SizedBox(height: 40),

              // Footer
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
      bottomNavigationBar: const StatusFooter(),
    );
  }
}