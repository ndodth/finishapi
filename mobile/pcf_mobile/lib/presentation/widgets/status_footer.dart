import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../../data/datasources/remote/health_service.dart';
import '../../data/models/health_status.dart';
import '../../l10n/app_localizations.dart';

enum ConnectionStatus {
  connecting,
  connected,
  backendOffline,
  databaseOffline,
}

class StatusFooter extends StatefulWidget {
  const StatusFooter({super.key});

  @override
  State<StatusFooter> createState() => _StatusFooterState();
}

class _StatusFooterState extends State<StatusFooter> {
  @override
  void initState() {
    super.initState();
    // Perform initial health check
    WidgetsBinding.instance.addPostFrameCallback((_) {
      Provider.of<HealthService>(context, listen: false).performHealthCheck();
    });
  }

  ConnectionStatus _getConnectionStatus(HealthCheckResult? result) {
    if (result == null) {
      return ConnectionStatus.connecting;
    }

    if (!result.isSuccess) {
      return ConnectionStatus.backendOffline;
    }

    if (result.healthStatus?.isUnhealthy == true) {
      // Check if it's specifically database issue
      final databaseCheck = result.healthStatus!.checks.firstWhere(
        (check) => check.name?.toLowerCase().contains('database') == true,
        orElse: () => HealthCheck(name: '', status: 'Unknown', description: ''),
      );

      if (databaseCheck.status != null && databaseCheck.status!.toLowerCase() != 'healthy') {
        return ConnectionStatus.databaseOffline;
      }
    }

    return ConnectionStatus.connected;
  }

  Color _getStatusColor(ConnectionStatus status) {
    switch (status) {
      case ConnectionStatus.connecting:
        return const Color(0xFF9E9E9E); // Neutral Grey
      case ConnectionStatus.connected:
        return const Color(0xFF4CAF50); // Natural Green
      case ConnectionStatus.backendOffline:
        return const Color(0xFFD32F2F); // Natural Red
      case ConnectionStatus.databaseOffline:
        return const Color(0xFFFF8F00); // Natural Orange
    }
  }

  IconData _getStatusIcon(ConnectionStatus status) {
    switch (status) {
      case ConnectionStatus.connecting:
        return Icons.sync;
      case ConnectionStatus.connected:
        return Icons.check_circle;
      case ConnectionStatus.backendOffline:
        return Icons.error;
      case ConnectionStatus.databaseOffline:
        return Icons.warning;
    }
  }

  String _getStatusText(ConnectionStatus status, AppLocalizations l10n) {
    switch (status) {
      case ConnectionStatus.connecting:
        return l10n.loading;
      case ConnectionStatus.connected:
        return l10n.serverReady;
      case ConnectionStatus.backendOffline:
        return l10n.connectionFailed;
      case ConnectionStatus.databaseOffline:
        return l10n.serverDegraded;
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);

    return Consumer<HealthService>(
      builder: (context, healthService, child) {
        final result = healthService.lastResult;
        final status = _getConnectionStatus(result);
        final color = _getStatusColor(status);
        final icon = _getStatusIcon(status);
        final text = _getStatusText(status, l10n);

        return Container(
          width: double.infinity,
          padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 8),
          decoration: BoxDecoration(
            color: color.withValues(alpha: 0.1),
            border: Border(
              top: BorderSide(
                color: color.withValues(alpha: 0.3),
                width: 1,
              ),
            ),
          ),
          child: SafeArea(
            top: false,
            child: LayoutBuilder(
              builder: (context, constraints) {
                final isVeryNarrow = constraints.maxWidth < 250;
                return Row(
                  mainAxisAlignment: MainAxisAlignment.center,
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    status == ConnectionStatus.connecting
                        ? SizedBox(
                            width: 12,
                            height: 12,
                            child: CircularProgressIndicator(
                              strokeWidth: 1.5,
                              valueColor: AlwaysStoppedAnimation<Color>(color),
                            ),
                          )
                        : Icon(
                            icon,
                            size: 12,
                            color: color,
                          ),
                    const SizedBox(width: 6),
                    Flexible(
                      child: Text(
                        text,
                        style: TextStyle(
                          fontSize: isVeryNarrow ? 10 : 11,
                          color: color,
                          fontWeight: FontWeight.w500,
                        ),
                        overflow: TextOverflow.ellipsis,
                        maxLines: 1,
                      ),
                    ),
                    if (!isVeryNarrow && result != null && result.healthStatus?.checks != null && result.healthStatus!.checks.isNotEmpty) ...[
                      const SizedBox(width: 6),
                      Text(
                        '${result.healthStatus!.checks.first.responseTime ?? 0}ms',
                        style: TextStyle(
                          fontSize: 9,
                          color: color.withValues(alpha: 0.7),
                        ),
                      ),
                    ],
                  ],
                );
              },
            ),
          ),
        );
      },
    );
  }
}