using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace BedsideClock
{
    internal sealed class Timetable
    {
        private const string Header = "date,fajr,zuhr_asr,maghrib_isha";
        private readonly Dictionary<DateTime, TimeSpan[]> times;
        public readonly int Year;

        private Timetable(Dictionary<DateTime, TimeSpan[]> times, int year)
        {
            this.times = times;
            Year = year;
        }

        public Prayer[] ForDate(DateTime date)
        {
            TimeSpan[] values = times[date.Date];
            return PrayerSchedule.AtLocalTimes(date, values[0], values[1], values[2]);
        }

        public static Timetable Read(TextReader input)
        {
            if (!String.Equals(input.ReadLine(), Header, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("CSV needs these columns: " + Header);
            var values = new Dictionary<DateTime, TimeSpan[]>();
            int year = 0;
            string line;
            while ((line = input.ReadLine()) != null)
            {
                if (String.IsNullOrWhiteSpace(line))
                    continue;
                string[] fields = line.Split(',');
                DateTime date;
                if (fields.Length != 4 || !DateTime.TryParseExact(fields[0].Trim(), "yyyy-MM-dd",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
                    throw new InvalidDataException("Each row needs a date in YYYY-MM-DD format and three times.");
                if (year == 0)
                    year = date.Year;
                if (date.Year != year || values.ContainsKey(date))
                    throw new InvalidDataException("Include each date of one year exactly once.");
                var day = new TimeSpan[3];
                for (int i = 0; i < day.Length; i++)
                {
                    DateTime hour;
                    if (!DateTime.TryParseExact(fields[i + 1].Trim(), "HH:mm", CultureInfo.InvariantCulture,
                        DateTimeStyles.None, out hour))
                        throw new InvalidDataException("Use 24-hour HH:mm times. Check " + fields[0] + ".");
                    day[i] = hour.TimeOfDay;
                }
                if (day[0] >= day[1] || day[1] >= day[2])
                    throw new InvalidDataException("Prayer times must be in order. Check " + fields[0] + ".");
                values.Add(date, day);
            }
            if (year == 0 || values.Count != (DateTime.IsLeapYear(year) ? 366 : 365))
                throw new InvalidDataException("The timetable needs every date of the year.");
            return new Timetable(values, year);
        }
    }
}
