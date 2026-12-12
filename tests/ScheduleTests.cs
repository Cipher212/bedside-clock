using System;
using BedsideClock;

internal static class ScheduleTests
{
    private static int assertions;

    private static void Equal(object expected, object actual)
    {
        assertions++;
        if (!Equals(expected, actual))
            throw new Exception("Expected " + expected + ", got " + actual);
    }

    private static void CheckDay(int year, int month, int day, string expected)
    {
        var events = PrayerSchedule.ForDate(new DateTime(year, month, day));
        Equal(expected, String.Join(" ", Array.ConvertAll(events, p => p.At.ToString("HH:mm"))));
    }

    private static void Main()
    {
        // Fixtures from the Jaffari Center website using the correct Eastern DST flag.
        CheckDay(2026, 12, 11, "06:12 12:30 17:45");
        CheckDay(2027, 3, 13, "05:36 12:46 19:00");
        CheckDay(2027, 3, 14, "06:35 13:46 20:01");
        CheckDay(2027, 6, 21, "04:54 13:39 21:08");
        var times = PrayerSchedule.ForDate(new DateTime(2026, 12, 11));
        Equal("Fajr", times[0].Name);
        Equal("Zuhr / Asr", times[1].Name);
        Equal("Maghrib / Isha", times[2].Name);
        var fajr = times[0];
        Equal(false, fajr.IsDue(fajr.At.AddSeconds(-1), null));
        Equal(true, fajr.IsDue(fajr.At, null));
        Equal(true, fajr.IsDue(fajr.At.AddSeconds(89), null));
        Equal(false, fajr.IsDue(fajr.At.AddSeconds(90), null));
        Equal(false, fajr.IsDue(fajr.At.AddSeconds(3), fajr.At));
        Equal(true, fajr.IsDue(fajr.At, fajr.At.AddDays(-1)));
        var day = new DateTime(2026, 12, 11);
        Equal("Nighttime", DayPart.At(day.AddHours(5), 6, 17, 21));
        Equal("Morning", DayPart.At(day.AddHours(6), 6, 17, 21));
        Equal("Afternoon", DayPart.At(day.AddHours(12), 6, 17, 21));
        Equal("Evening", DayPart.At(day.AddHours(17), 6, 17, 21));
        Equal("Nighttime", DayPart.At(day.AddHours(21), 6, 17, 21));
        Equal(new DateTime(2026, 12, 11, 23, 30, 0),
            PrayerSchedule.InAtlanta(new DateTimeOffset(2026, 12, 12, 4, 30, 0, TimeSpan.Zero)).DateTime);
        Console.WriteLine("{0} clock and schedule checks passed.", assertions);
    }
}
