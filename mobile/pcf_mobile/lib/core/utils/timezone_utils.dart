import 'package:timezone/timezone.dart' as tz;
import 'package:timezone/data/latest.dart' as tz;

class TimezoneUtils {
  static bool _initialized = false;

  static Future<void> initialize() async {
    if (!_initialized) {
      tz.initializeTimeZones();
      _initialized = true;
    }
  }

  static String getDeviceTimezone() {
    try {
      // Get device timezone
      final deviceTimezone = DateTime.now().timeZoneName;
      return deviceTimezone;
    } catch (e) {
      // Fallback to UTC if unable to get device timezone
      return 'UTC';
    }
  }

  static tz.Location getTimezoneLocation(String? timezoneName) {
    try {
      if (timezoneName == null || timezoneName.isEmpty) {
        // Use device timezone as fallback
        return tz.local;
      }

      // Try to get the timezone location
      final location = tz.getLocation(timezoneName);
      return location;
    } catch (e) {
      // If timezone is not found, fallback to local timezone
      return tz.local;
    }
  }

  static DateTime convertToTimezone(DateTime utcDateTime, String? timezoneName) {
    try {
      if (timezoneName == null || timezoneName.isEmpty) {
        return utcDateTime.toLocal();
      }

      final location = getTimezoneLocation(timezoneName);
      final utcTz = tz.TZDateTime.from(utcDateTime, tz.UTC);
      final convertedTime = tz.TZDateTime.from(utcTz, location);

      return convertedTime;
    } catch (e) {
      // Fallback to local time if conversion fails
      return utcDateTime.toLocal();
    }
  }

  static String formatDateTime(
    DateTime dateTime,
    String? timezoneName, {
    bool showTimezone = false,
    String? locale,
  }) {
    try {
      final convertedTime = convertToTimezone(dateTime, timezoneName);

      final day = convertedTime.day.toString().padLeft(2, '0');
      final month = convertedTime.month.toString().padLeft(2, '0');
      final year = convertedTime.year.toString();
      final hour = convertedTime.hour.toString().padLeft(2, '0');
      final minute = convertedTime.minute.toString().padLeft(2, '0');

      String formatted;

      // Format based on locale preference
      if (locale == 'th') {
        // Thai format: dd/mm/yyyy hh:mm
        formatted = '$day/$month/$year $hour:$minute';
      } else {
        // English format: mm/dd/yyyy hh:mm
        formatted = '$month/$day/$year $hour:$minute';
      }

      if (showTimezone && timezoneName != null) {
        final tzAbbr = _getTimezoneAbbreviation(timezoneName);
        formatted += ' $tzAbbr';
      }

      return formatted;
    } catch (e) {
      // Fallback formatting
      return '${dateTime.day}/${dateTime.month}/${dateTime.year} '
          '${dateTime.hour.toString().padLeft(2, '0')}:'
          '${dateTime.minute.toString().padLeft(2, '0')}';
    }
  }

  static String _getTimezoneAbbreviation(String timezoneName) {
    try {
      final location = getTimezoneLocation(timezoneName);
      final now = tz.TZDateTime.now(location);
      return now.timeZoneName;
    } catch (e) {
      return timezoneName;
    }
  }

  static String getRelativeTime(DateTime dateTime, String? timezoneName, String? locale) {
    try {
      final now = DateTime.now();
      final convertedTime = convertToTimezone(dateTime, timezoneName);
      final difference = now.difference(convertedTime);

      if (locale == 'th') {
        return _getRelativeTimeInThai(difference);
      } else {
        return _getRelativeTimeInEnglish(difference);
      }
    } catch (e) {
      return formatDateTime(dateTime, timezoneName, locale: locale);
    }
  }

  static String _getRelativeTimeInThai(Duration difference) {
    if (difference.inDays > 0) {
      return '${difference.inDays} วันที่แล้ว';
    } else if (difference.inHours > 0) {
      return '${difference.inHours} ชั่วโมงที่แล้ว';
    } else if (difference.inMinutes > 0) {
      return '${difference.inMinutes} นาทีที่แล้ว';
    } else {
      return 'เมื่อสักครู่';
    }
  }

  static String _getRelativeTimeInEnglish(Duration difference) {
    if (difference.inDays > 0) {
      return '${difference.inDays} day${difference.inDays > 1 ? 's' : ''} ago';
    } else if (difference.inHours > 0) {
      return '${difference.inHours} hour${difference.inHours > 1 ? 's' : ''} ago';
    } else if (difference.inMinutes > 0) {
      return '${difference.inMinutes} minute${difference.inMinutes > 1 ? 's' : ''} ago';
    } else {
      return 'Just now';
    }
  }

  static List<String> getCommonTimezones() {
    return [
      'UTC',
      'Asia/Bangkok',
      'Asia/Jakarta',
      'Asia/Singapore',
      'Asia/Kuala_Lumpur',
      'Asia/Manila',
      'Asia/Hong_Kong',
      'Asia/Tokyo',
      'America/New_York',
      'America/Los_Angeles',
      'Europe/London',
      'Europe/Paris',
      'Australia/Sydney',
    ];
  }

  static String getTimezoneDisplayName(String timezoneName, String? locale) {
    final timezoneMap = {
      'UTC': locale == 'th' ? 'เวลาสากล (UTC)' : 'Coordinated Universal Time (UTC)',
      'Asia/Bangkok': locale == 'th' ? 'เวลาประเทศไทย (ICT)' : 'Thailand Time (ICT)',
      'Asia/Jakarta': locale == 'th' ? 'เวลาอินโดนีเซียตะวันตก (WIB)' : 'Western Indonesia Time (WIB)',
      'Asia/Singapore': locale == 'th' ? 'เวลาสิงคโปร์ (SGT)' : 'Singapore Time (SGT)',
      'Asia/Kuala_Lumpur': locale == 'th' ? 'เวลามาเลเซีย (MYT)' : 'Malaysia Time (MYT)',
      'Asia/Manila': locale == 'th' ? 'เวลาฟิลิปปินส์ (PST)' : 'Philippines Time (PST)',
      'Asia/Hong_Kong': locale == 'th' ? 'เวลาฮ่องกง (HKT)' : 'Hong Kong Time (HKT)',
      'Asia/Tokyo': locale == 'th' ? 'เวลาญี่ปุ่น (JST)' : 'Japan Standard Time (JST)',
      'America/New_York': locale == 'th' ? 'เวลาตะวันออกอเมริกา (EST/EDT)' : 'Eastern Time (EST/EDT)',
      'America/Los_Angeles': locale == 'th' ? 'เวลาตะวันตกอเมริกา (PST/PDT)' : 'Pacific Time (PST/PDT)',
      'Europe/London': locale == 'th' ? 'เวลาอังกฤษ (GMT/BST)' : 'British Time (GMT/BST)',
      'Europe/Paris': locale == 'th' ? 'เวลายุโรปกลาง (CET/CEST)' : 'Central European Time (CET/CEST)',
      'Australia/Sydney': locale == 'th' ? 'เวลาออสเตรเลียตะวันออก (AEST/AEDT)' : 'Australian Eastern Time (AEST/AEDT)',
    };

    return timezoneMap[timezoneName] ?? timezoneName;
  }
}