import 'package:flutter_test/flutter_test.dart';
import 'package:flutter_dotenv/flutter_dotenv.dart';
import 'package:pcf_mobile/data/datasources/remote/health_service.dart';
import 'package:pcf_mobile/data/models/health_status.dart';

void main() {
  group('HealthService Tests', () {
    late HealthService healthService;

    setUpAll(() async {
      // Initialize dotenv with test values
      await dotenv.load(mergeWith: {
        'API_BASE_URL': 'http://localhost:5000',
        'API_TIMEOUT': '10000',
        'HEALTH_CHECK_INTERVAL': '30000',
      });
    });

    setUp(() {
      healthService = HealthService();
    });

    test('should create HealthService instance', () {
      expect(healthService, isNotNull);
      expect(healthService, isA<HealthService>());
    });

    test('should handle network connectivity check', () async {
      // This test checks if the method exists and can be called
      expect(() async => await healthService.hasInternetConnection(),
             returnsNormally);
    });

    test('should return HealthCheckResult with proper structure', () async {
      // Test that performHealthCheck returns the expected result structure
      final result = await healthService.performHealthCheck();

      expect(result, isA<HealthCheckResult>());
      expect(result.isSuccess, isA<bool>());

      // If success, should have healthStatus, if not, should have error message
      if (result.isSuccess) {
        expect(result.healthStatus, isNotNull);
        expect(result.errorMessage, isNull);
      } else {
        expect(result.healthStatus, isNull);
        expect(result.errorMessage, isNotNull);
      }
    });
  });

  group('HealthStatusResponse Tests', () {
    test('should create HealthStatusResponse from JSON', () {
      final json = {
        'status': 'Healthy',
        'version': '1.0.0',
        'timestamp': '2024-01-01T12:00:00Z',
        'checks': [
          {
            'name': 'Backend',
            'status': 'Healthy',
            'description': 'Backend is running',
            'responseTime': 100
          }
        ],
        'serverTimezone': 'Asia/Bangkok'
      };

      final healthStatus = HealthStatusResponse.fromJson(json);

      expect(healthStatus.status, equals('Healthy'));
      expect(healthStatus.version, equals('1.0.0'));
      expect(healthStatus.checks.length, equals(1));
      expect(healthStatus.checks[0].name, equals('Backend'));
      expect(healthStatus.serverTimezone, equals('Asia/Bangkok'));
      expect(healthStatus.isHealthy, isTrue);
      expect(healthStatus.isDegraded, isFalse);
      expect(healthStatus.isUnhealthy, isFalse);
    });

    test('should handle missing serverTimezone in JSON', () {
      final json = {
        'status': 'Degraded',
        'version': '1.0.0',
        'timestamp': '2024-01-01T12:00:00Z',
        'checks': []
      };

      final healthStatus = HealthStatusResponse.fromJson(json);

      expect(healthStatus.status, equals('Degraded'));
      expect(healthStatus.serverTimezone, isNull);
      expect(healthStatus.isHealthy, isFalse);
      expect(healthStatus.isDegraded, isTrue);
      expect(healthStatus.isUnhealthy, isFalse);
    });
  });

  group('HealthCheck Tests', () {
    test('should create HealthCheck from JSON', () {
      final json = {
        'name': 'Database',
        'status': 'Unhealthy',
        'description': 'Database connection failed',
        'responseTime': 5000
      };

      final healthCheck = HealthCheck.fromJson(json);

      expect(healthCheck.name, equals('Database'));
      expect(healthCheck.status, equals('Unhealthy'));
      expect(healthCheck.description, equals('Database connection failed'));
      expect(healthCheck.responseTime, equals(5000));
    });
  });
}