import 'dart:convert';
import 'dart:io';
import 'package:flutter/foundation.dart';
import 'package:flutter/material.dart';
import 'package:http/http.dart' as http;
import 'package:connectivity_plus/connectivity_plus.dart';
import 'package:flutter_dotenv/flutter_dotenv.dart';
import '../../models/health_status.dart';

class HealthService extends ChangeNotifier {
  static final HealthService _instance = HealthService._internal();
  factory HealthService() => _instance;
  HealthService._internal();

  HealthCheckResult? _lastResult;
  bool _isChecking = false;

  HealthCheckResult? get lastResult => _lastResult;
  bool get isChecking => _isChecking;

  final String _baseUrl = dotenv.env['API_BASE_URL'] ?? 'http://localhost:5101';
  final int _timeout = int.parse(dotenv.env['API_TIMEOUT'] ?? '10000');

  Future<bool> hasInternetConnection() async {
    try {
      final connectivityResults = await Connectivity().checkConnectivity();
      return !connectivityResults.contains(ConnectivityResult.none);
    } catch (e) {
      return false;
    }
  }

  Future<HealthStatusResponse?> checkBackendHealth() async {
    try {
      // Check internet connectivity first
      if (!await hasInternetConnection()) {
        throw const SocketException('No internet connection');
      }

      final response = await http
          .get(
            Uri.parse('$_baseUrl/healthstatus'),
            headers: {
              'Content-Type': 'application/json',
              'Accept': 'application/json',
            },
          )
          .timeout(Duration(milliseconds: _timeout));

      if (response.statusCode == 200 || response.statusCode == 503) {
        final data = json.decode(response.body);
        return HealthStatusResponse.fromJson(data);
      } else {
        throw HttpException('HTTP ${response.statusCode}: ${response.reasonPhrase}');
      }
    } on SocketException catch (e) {
      throw HealthServiceException('no_internet_connection: ${e.message}');
    } on HttpException catch (e) {
      throw HealthServiceException('server_error: ${e.message}');
    } on FormatException catch (e) {
      throw HealthServiceException('invalid_data_from_server: ${e.message}');
    } catch (e) {
      throw HealthServiceException('unexpected_error: ${e.toString()}');
    }
  }

  Future<HealthCheckResult> performHealthCheck() async {
    if (_isChecking) return _lastResult ?? _getDefaultErrorResult();

    _isChecking = true;
    notifyListeners();

    try {
      final healthStatus = await checkBackendHealth();
      if (healthStatus != null) {
        _lastResult = HealthCheckResult(
          isSuccess: true,
          healthStatus: healthStatus,
          errorMessage: null,
        );
      } else {
        _lastResult = HealthCheckResult(
          isSuccess: false,
          healthStatus: null,
          errorMessage: 'cannot_check_status',
        );
      }
    } on HealthServiceException catch (e) {
      _lastResult = HealthCheckResult(
        isSuccess: false,
        healthStatus: null,
        errorMessage: e.message,
      );
    } catch (e) {
      _lastResult = HealthCheckResult(
        isSuccess: false,
        healthStatus: null,
        errorMessage: 'checking_error: ${e.toString()}',
      );
    } finally {
      _isChecking = false;
      notifyListeners();
    }

    return _lastResult!;
  }

  HealthCheckResult _getDefaultErrorResult() {
    return HealthCheckResult(
      isSuccess: false,
      healthStatus: null,
      errorMessage: 'connection_failed',
    );
  }
}

class HealthServiceException implements Exception {
  final String message;
  HealthServiceException(this.message);

  @override
  String toString() => 'HealthServiceException: $message';
}

class HealthCheckResult {
  final bool isSuccess;
  final HealthStatusResponse? healthStatus;
  final String? errorMessage;

  HealthCheckResult({
    required this.isSuccess,
    this.healthStatus,
    this.errorMessage,
  });
}