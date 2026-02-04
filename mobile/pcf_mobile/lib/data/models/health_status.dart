class HealthCheck {
  final String? name;
  final String? status;
  final String? description;
  final int? responseTime;

  HealthCheck({
    this.name,
    this.status,
    this.description,
    this.responseTime,
  });

  factory HealthCheck.fromJson(Map<String, dynamic> json) {
    return HealthCheck(
      name: json['name'] as String?,
      status: json['status'] as String?,
      description: json['description'] as String?,
      responseTime: json['responseTime'] as int?,
    );
  }
}

class HealthStatusResponse {
  final String status;
  final String version;
  final DateTime timestamp;
  final List<HealthCheck> checks;
  final String? serverTimezone;

  HealthStatusResponse({
    required this.status,
    required this.version,
    required this.timestamp,
    required this.checks,
    this.serverTimezone,
  });

  factory HealthStatusResponse.fromJson(Map<String, dynamic> json) {
    return HealthStatusResponse(
      status: json['status'] as String,
      version: json['version'] as String,
      timestamp: DateTime.parse(json['timestamp'] as String),
      checks: (json['checks'] as List<dynamic>)
          .map((check) => HealthCheck.fromJson(check as Map<String, dynamic>))
          .toList(),
      serverTimezone: json['serverTimezone'] as String?,
    );
  }

  bool get isHealthy => status == 'Healthy';
  bool get isDegraded => status == 'Degraded';
  bool get isUnhealthy => status == 'Unhealthy';
}

class HealthStatus {
  static const String healthy = 'Healthy';
  static const String degraded = 'Degraded';
  static const String unhealthy = 'Unhealthy';
}