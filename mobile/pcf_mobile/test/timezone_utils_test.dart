import 'package:flutter_test/flutter_test.dart';
import 'package:pcf_mobile/core/utils/timezone_utils.dart';

void main() {
  group('TimezoneUtils Tests', () {
    setUpAll(() async {
      await TimezoneUtils.initialize();
    });

    test('should initialize timezone data', () async {
      // Test initialization doesn't throw
      expect(() async => await TimezoneUtils.initialize(), returnsNormally);
    });

    test('should get device timezone', () {
      final deviceTimezone = TimezoneUtils.getDeviceTimezone();
      expect(deviceTimezone, isA<String>());
      expect(deviceTimezone, isNotEmpty);
    });

    test('should convert UTC time to timezone', () {
      final utcTime = DateTime.utc(2024, 1, 1, 12, 0, 0);
      final bangkokTime = TimezoneUtils.convertToTimezone(utcTime, 'Asia/Bangkok');

      expect(bangkokTime, isA<DateTime>());
      // Bangkok is UTC+7, so 12:00 UTC should be 19:00 Bangkok
      expect(bangkokTime.hour, equals(19));
    });

    test('should format datetime with timezone', () {
      final testTime = DateTime(2024, 1, 15, 14, 30, 0);

      // Test Thai locale formatting
      final thaiFormat = TimezoneUtils.formatDateTime(
        testTime,
        'Asia/Bangkok',
        locale: 'th'
      );
      expect(thaiFormat, contains('15/01/2024'));
      expect(thaiFormat, contains('14:30'));

      // Test English locale formatting
      final englishFormat = TimezoneUtils.formatDateTime(
        testTime,
        'Asia/Bangkok',
        locale: 'en'
      );
      expect(englishFormat, contains('01/15/2024'));
      expect(englishFormat, contains('14:30'));
    });

    test('should get timezone display name', () {
      final thaiName = TimezoneUtils.getTimezoneDisplayName('Asia/Bangkok', 'th');
      final englishName = TimezoneUtils.getTimezoneDisplayName('Asia/Bangkok', 'en');

      expect(thaiName, contains('ไทย'));
      expect(englishName, contains('Thailand'));
    });

    test('should get relative time', () {
      final now = DateTime.now();
      final oneHourAgo = now.subtract(const Duration(hours: 1));

      final thaiRelative = TimezoneUtils.getRelativeTime(oneHourAgo, null, 'th');
      final englishRelative = TimezoneUtils.getRelativeTime(oneHourAgo, null, 'en');

      expect(thaiRelative, contains('ชั่วโมง'));
      expect(englishRelative, contains('hour'));
    });

    test('should return common timezones list', () {
      final timezones = TimezoneUtils.getCommonTimezones();

      expect(timezones, isA<List<String>>());
      expect(timezones, isNotEmpty);
      expect(timezones, contains('UTC'));
      expect(timezones, contains('Asia/Bangkok'));
    });

    test('should handle invalid timezone gracefully', () {
      final invalidTime = TimezoneUtils.convertToTimezone(
        DateTime.now(),
        'Invalid/Timezone'
      );

      expect(invalidTime, isA<DateTime>());
    });
  });
}