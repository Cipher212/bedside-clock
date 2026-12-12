using System;

namespace BedsideClock
{
    internal sealed class Prayer
    {
        public readonly string Name;
        public readonly DateTimeOffset At;

        public Prayer(string name, DateTimeOffset at)
        {
            Name = name;
            At = at;
        }

        public bool IsDue(DateTimeOffset now, DateTimeOffset? lastPlayed)
        {
            return now >= At && now < At.AddSeconds(3) && !(lastPlayed >= At);
        }
    }

    internal static class DayPart
    {
        public static string At(DateTime time, int morning, int evening, int night, int afternoon = 12)
        {
            if (time.Hour < morning || time.Hour >= night)
                return "Nighttime";
            if (time.Hour < afternoon)
                return "Morning";
            return time.Hour < evening ? "Afternoon" : "Evening";
        }
    }

    internal static class PrayerSchedule
    {
        private const double Latitude = 34;
        private const double Longitude = -84;
        private const double Radians = Math.PI / 180;
        private static readonly DateTime J2000 = new DateTime(2000, 1, 1, 12, 0, 0);
        private static readonly TimeZoneInfo Eastern = TimeZoneInfo.FindSystemTimeZoneById("Eastern Standard Time");

        public static DateTimeOffset InAtlanta(DateTimeOffset time)
        {
            return TimeZoneInfo.ConvertTime(time, Eastern);
        }

        public static Prayer[] ForDate(DateTime date)
        {
            date = DateTime.SpecifyKind(date.Date, DateTimeKind.Unspecified);
            double solarDay = (date - J2000).TotalDays - Longitude / 360;
            TimeSpan offset = Eastern.GetUtcOffset(date.AddHours(12));
            double zoneCorrection = offset.TotalHours - Longitude / 15;

            // Match the Jaffari Center's online timetable settings and its
            // initial event estimates of 05:00, 12:00 and 18:00 solar time.
            double fajr = SunEvent(solarDay + 5.0 / 24, 16, -1);
            double zuhr = SolarNoon(solarDay + 12.0 / 24) + 1.0 / 60;
            double maghrib = SunEvent(solarDay + 18.0 / 24, 0.833, 1) + 18.0 / 60;
            return AtLocalTimes(date, RoundedTime(fajr + zoneCorrection),
                RoundedTime(zuhr + zoneCorrection), RoundedTime(maghrib + zoneCorrection));
        }

        public static Prayer[] AtLocalTimes(DateTime date, TimeSpan fajr, TimeSpan zuhr, TimeSpan maghrib)
        {
            date = DateTime.SpecifyKind(date.Date, DateTimeKind.Unspecified);
            return new[] {
                new Prayer("Fajr", EasternTime(date + fajr)),
                new Prayer("Zuhr / Asr", EasternTime(date + zuhr)),
                new Prayer("Maghrib / Isha", EasternTime(date + maghrib))
            };
        }

        private static DateTimeOffset EasternTime(DateTime date)
        {
            return new DateTimeOffset(date, Eastern.GetUtcOffset(date));
        }

        private static TimeSpan RoundedTime(double hours)
        {
            return TimeSpan.FromMinutes(Math.Floor(hours * 60 + 0.5));
        }

        private static double SunEvent(double days, double depression, int direction)
        {
            double declination;
            double noon = SolarNoon(days, out declination);
            double latitude = Latitude * Radians;
            double cosHourAngle = (-Math.Sin(depression * Radians) - Math.Sin(latitude) * Math.Sin(declination))
                / (Math.Cos(latitude) * Math.Cos(declination));
            return noon + direction * Math.Acos(cosHourAngle) / (15 * Radians);
        }

        private static double SolarNoon(double days)
        {
            double declination;
            return SolarNoon(days, out declination);
        }

        private static double SolarNoon(double days, out double declination)
        {
            // Solar position and equation of time from the U.S. Naval Observatory.
            double anomaly = WrapDegrees(357.529 + 0.98560028 * days) * Radians;
            double meanLongitude = WrapDegrees(280.459 + 0.98564736 * days);
            double apparentLongitude = (meanLongitude + 1.915 * Math.Sin(anomaly)
                + 0.020 * Math.Sin(2 * anomaly)) * Radians;
            double obliquity = (23.439 - 0.00000036 * days) * Radians;
            double rightAscension = Math.Atan2(Math.Cos(obliquity) * Math.Sin(apparentLongitude),
                Math.Cos(apparentLongitude)) / Radians;
            declination = Math.Asin(Math.Sin(obliquity) * Math.Sin(apparentLongitude));
            return 12 - (WrapDegrees(meanLongitude - rightAscension + 180) - 180) / 15;
        }

        private static double WrapDegrees(double degrees)
        {
            return degrees - 360 * Math.Floor(degrees / 360);
        }
    }
}
