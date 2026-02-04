import 'package:flutter/material.dart';
import '../../data/datasources/remote/health_service.dart';
import '../../data/models/health_status.dart';
import '../../l10n/app_localizations.dart';
import '../../core/utils/timezone_utils.dart';

class HealthStatusWidget extends StatelessWidget {
  final HealthCheckResult result;
  final bool showDetails;

  const HealthStatusWidget({
    super.key,
    required this.result,
    this.showDetails = false,
  });

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);

    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        // Main Status Display
        Row(
          children: [
            _buildStatusIcon(),
            const SizedBox(width: 12),
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(
                    _getStatusTitle(l10n),
                    style: TextStyle(
                      fontSize: 16,
                      fontWeight: FontWeight.bold,
                      color: _getStatusColor(),
                    ),
                  ),
                  const SizedBox(height: 4),
                  Text(
                    _getStatusDescription(context, l10n),
                    style: const TextStyle(
                      fontSize: 14,
                      color: Colors.grey,
                    ),
                  ),
                ],
              ),
            ),
          ],
        ),

        if (showDetails && result.isSuccess && result.healthStatus != null) ...[
          const SizedBox(height: 16),
          const Divider(),
          const SizedBox(height: 16),
          _buildDetailedStatus(context, l10n),
        ],
      ],
    );
  }

  Widget _buildStatusIcon() {
    IconData iconData;
    Color color;

    if (!result.isSuccess) {
      iconData = Icons.error_outline;
      color = Colors.red;
    } else if (result.healthStatus?.isHealthy == true) {
      iconData = Icons.check_circle_outline;
      color = Colors.green;
    } else if (result.healthStatus?.isDegraded == true) {
      iconData = Icons.warning_amber_outlined;
      color = Colors.orange;
    } else {
      iconData = Icons.cancel_outlined;
      color = Colors.red;
    }

    return Container(
      padding: const EdgeInsets.all(8),
      decoration: BoxDecoration(
        color: color.withValues(alpha: 0.1),
        borderRadius: BorderRadius.circular(8),
      ),
      child: Icon(
        iconData,
        color: color,
        size: 24,
      ),
    );
  }

  Color _getStatusColor() {
    if (!result.isSuccess) return Colors.red;
    if (result.healthStatus?.isHealthy == true) return Colors.green;
    if (result.healthStatus?.isDegraded == true) return Colors.orange;
    return Colors.red;
  }

  String _getStatusTitle(AppLocalizations l10n) {
    if (!result.isSuccess) return l10n.connectionFailed;
    if (result.healthStatus?.isHealthy == true) return l10n.serverReady;
    if (result.healthStatus?.isDegraded == true) return l10n.serverDegraded;
    return l10n.serverUnavailable;
  }

  String _getStatusDescription(BuildContext context, AppLocalizations l10n) {
    if (!result.isSuccess) {
      return _getLocalizedErrorMessage(result.errorMessage ?? l10n.connectionFailed, l10n);
    }

    final healthStatus = result.healthStatus!;
    final locale = Localizations.localeOf(context).languageCode;

    final formattedTime = TimezoneUtils.formatDateTime(
      healthStatus.timestamp,
      healthStatus.serverTimezone,
      locale: locale,
      showTimezone: true,
    );

    return '${l10n.version} ${healthStatus.version} - $formattedTime';
  }

  String _getLocalizedErrorMessage(String errorKey, AppLocalizations l10n) {
    // Handle error keys with parameters
    if (errorKey.startsWith('no_internet_connection:')) {
      return l10n.noInternetConnection;
    }
    if (errorKey.startsWith('server_error:')) {
      return l10n.serverError;
    }
    if (errorKey.startsWith('invalid_data_from_server:')) {
      return l10n.invalidDataFromServer;
    }
    if (errorKey.startsWith('unexpected_error:')) {
      return l10n.unexpectedError;
    }
    if (errorKey.startsWith('checking_error:')) {
      return l10n.checkingError;
    }

    // Handle simple error keys
    switch (errorKey) {
      case 'cannot_check_status':
        return l10n.cannotCheckStatus;
      case 'no_internet_connection':
        return l10n.noInternetConnection;
      case 'server_error':
        return l10n.serverError;
      case 'invalid_data_from_server':
        return l10n.invalidDataFromServer;
      case 'unexpected_error':
        return l10n.unexpectedError;
      case 'checking_error':
        return l10n.checkingError;
      default:
        return errorKey; // Return original message if no localization found
    }
  }

  Widget _buildDetailedStatus(BuildContext context, AppLocalizations l10n) {
    final healthStatus = result.healthStatus!;
    final locale = Localizations.localeOf(context).languageCode;

    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Text(
          l10n.statusDetails,
          style: const TextStyle(
            fontSize: 14,
            fontWeight: FontWeight.bold,
          ),
        ),
        const SizedBox(height: 12),

        ...healthStatus.checks.map((check) => _buildHealthCheckItem(check, l10n)),

        const SizedBox(height: 12),

        // Additional Info
        Container(
          width: double.infinity,
          padding: const EdgeInsets.all(12),
          decoration: BoxDecoration(
            color: Colors.grey[50],
            borderRadius: BorderRadius.circular(8),
          ),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              _buildInfoRow(l10n.version, healthStatus.version),
              _buildInfoRow(
                l10n.checkTime,
                TimezoneUtils.formatDateTime(
                  healthStatus.timestamp,
                  healthStatus.serverTimezone,
                  locale: locale,
                  showTimezone: true,
                ),
              ),
              if (healthStatus.serverTimezone != null) ...[
                _buildInfoRow(
                  'Server Timezone',
                  TimezoneUtils.getTimezoneDisplayName(
                    healthStatus.serverTimezone!,
                    locale,
                  ),
                ),
              ],
              _buildInfoRow(
                l10n.overallStatus,
                healthStatus.status,
                statusColor: _getStatusColor(),
              ),
            ],
          ),
        ),
      ],
    );
  }

  Widget _buildHealthCheckItem(HealthCheck check, AppLocalizations l10n) {
    Color statusColor;
    IconData statusIcon;

    switch (check.status) {
      case HealthStatus.healthy:
        statusColor = Colors.green;
        statusIcon = Icons.check_circle;
        break;
      case HealthStatus.degraded:
        statusColor = Colors.orange;
        statusIcon = Icons.warning;
        break;
      case HealthStatus.unhealthy:
        statusColor = Colors.red;
        statusIcon = Icons.error;
        break;
      default:
        statusColor = Colors.grey;
        statusIcon = Icons.help;
    }

    return Container(
      margin: const EdgeInsets.only(bottom: 8),
      padding: const EdgeInsets.all(12),
      decoration: BoxDecoration(
        border: Border.all(color: statusColor.withValues(alpha: 0.3)),
        borderRadius: BorderRadius.circular(8),
      ),
      child: Row(
        children: [
          Icon(
            statusIcon,
            color: statusColor,
            size: 20,
          ),
          const SizedBox(width: 12),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(
                  check.name ?? 'Unknown',
                  style: const TextStyle(
                    fontWeight: FontWeight.bold,
                    fontSize: 14,
                  ),
                ),
                const SizedBox(height: 2),
                Text(
                  check.description ?? 'No description available',
                  style: const TextStyle(
                    fontSize: 12,
                    color: Colors.grey,
                  ),
                ),
              ],
            ),
          ),
          Column(
            crossAxisAlignment: CrossAxisAlignment.end,
            children: [
              Text(
                '${check.responseTime}ms',
                style: const TextStyle(
                  fontSize: 12,
                  fontWeight: FontWeight.bold,
                ),
              ),
              Text(
                check.status ?? 'Unknown',
                style: TextStyle(
                  fontSize: 12,
                  color: statusColor,
                  fontWeight: FontWeight.bold,
                ),
              ),
            ],
          ),
        ],
      ),
    );
  }

  Widget _buildInfoRow(String label, String value, {Color? statusColor}) {
    return Padding(
      padding: const EdgeInsets.symmetric(vertical: 2),
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          SizedBox(
            width: 80,
            child: Text(
              '$label:',
              style: const TextStyle(
                fontSize: 12,
                fontWeight: FontWeight.bold,
              ),
            ),
          ),
          Expanded(
            child: Text(
              value,
              style: TextStyle(
                fontSize: 12,
                color: statusColor ?? Colors.grey[700],
              ),
            ),
          ),
        ],
      ),
    );
  }
}