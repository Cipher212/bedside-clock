using System;
using System.IO;
using System.Text;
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
        Equal(true, fajr.IsDue(fajr.At.AddSeconds(2), null));
        Equal(false, fajr.IsDue(fajr.At.AddSeconds(3), null));
        Equal(false, fajr.IsDue(fajr.At.AddSeconds(1), fajr.At));
        Equal(true, fajr.IsDue(fajr.At, fajr.At.AddDays(-1)));
        var day = new DateTime(2026, 12, 11);
        Equal("Nighttime", DayPart.At(day.AddHours(5), 6, 17, 21));
        Equal("Morning", DayPart.At(day.AddHours(6), 6, 17, 21));
        Equal("Afternoon", DayPart.At(day.AddHours(12), 6, 17, 21));
        Equal("Evening", DayPart.At(day.AddHours(17), 6, 17, 21));
        Equal("Nighttime", DayPart.At(day.AddHours(21), 6, 17, 21));
        Equal(new DateTime(2026, 12, 11, 23, 30, 0),
            PrayerSchedule.InAtlanta(new DateTimeOffset(2026, 12, 12, 4, 30, 0, TimeSpan.Zero)).DateTime);
        using (var source = File.OpenText("data/atlanta-2026.csv"))
        {
            var timetable = Timetable.Read(source);
            Equal(2026, timetable.Year);
            Equal("17:46", timetable.ForDate(day)[2].At.ToString("HH:mm"));
            Equal("05:25", timetable.ForDate(new DateTime(2026, 5, 1))[0].At.ToString("HH:mm"));
            Equal("20:55", timetable.ForDate(new DateTime(2026, 8, 1))[2].At.ToString("HH:mm"));
        }
        var leap = new System.Text.StringBuilder("date,fajr,zuhr_asr,maghrib_isha\n");
        for (var date = new DateTime(2028, 1, 1); date.Year == 2028; date = date.AddDays(1))
            leap.AppendLine(date.ToString("yyyy-MM-dd") + ",05:30,12:30,18:30");
        var future = Timetable.Read(new StringReader(leap.ToString()));
        Equal(2028, future.Year);
        Equal("05:30", future.ForDate(new DateTime(2028, 2, 29))[0].At.ToString("HH:mm"));
        Invalid("date,fajr,zuhr_asr,maghrib_isha\n2027-01-01,05:30,12:30,18:30\n");
        Invalid(leap.ToString() + "2028-01-01,05:30,12:30,18:30\n");
        Invalid(leap.ToString().Replace("05:30", "25:30"));
        Invalid(leap.ToString().Replace("05:30", "15:30"));
        CheckWeather();
        Console.WriteLine("{0} clock and schedule checks passed.", assertions);
    }

    private static void CheckWeather()
    {
        const string json = "{\"properties\":{\"periods\":[{\"startTime\":\"2026-12-11T17:00:00-05:00\","
            + "\"endTime\":\"2026-12-11T18:00:00-05:00\",\"isDaytime\":false,\"temperature\":37,"
            + "\"temperatureUnit\":\"F\",\"shortForecast\":\"Clear\"}]}}";
        using (var source = new MemoryStream(Encoding.UTF8.GetBytes(json)))
        {
            var periods = WeatherService.ReadForecast(source);
            var start = new DateTimeOffset(2026, 12, 11, 17, 0, 0, TimeSpan.FromHours(-5));
            var period = WeatherService.At(periods, start);
            Equal("Clear", period.Description);
            Equal("37°F", period.Temperature(false));
            Equal("3°C", period.Temperature(true));
            Equal(WeatherIcon.Moon, period.Icon);
            Equal(null, WeatherService.At(periods, start.AddHours(1)));
            Equal(null, WeatherService.At(periods, start.AddSeconds(-1)));
            period.Description = "Slight Chance Rain Showers then Thunderstorms";
            Equal(WeatherIcon.Storm, period.Icon);
            period.Description = "Freezing Rain";
            Equal(WeatherIcon.Snow, period.Icon);
        }
    }

    private static void Invalid(string csv)
    {
        try { Timetable.Read(new StringReader(csv)); }
        catch (InvalidDataException) { assertions++; return; }
        throw new Exception("Invalid timetable was accepted.");
    }
}
