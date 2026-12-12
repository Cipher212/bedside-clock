namespace BedsideClock
{
    public enum ClockTheme { Daylight, NightSky, WhiteOnBlack, BlackOnWhite, YellowOnBlack, BlackOnYellow, BlueOnWhite, Grayscale }
    public enum ClockTypeface { SegoeUI, Arial, Verdana, Consolas }
    public enum ClockDateStyle { Full, MonthAndDay, Short, Hidden }
    public enum WeatherDisplay { Icon, IconAndTemperature, IconAndDescription, Hidden }

    public sealed class DisplayPreferences
    {
        public ClockTheme DayTheme = ClockTheme.Daylight;
        public ClockTheme NightTheme = ClockTheme.NightSky;
        public ClockTypeface Typeface = ClockTypeface.SegoeUI;
        public ClockDateStyle DateStyle = ClockDateStyle.Full;
        public WeatherDisplay Weather = WeatherDisplay.Icon;
        public int HeadingSize = 100;
        public int TimeSize = 100;
        public int AmPmSize = 100;
        public int DateSize = 100;
        public int WeatherSize = 42;
        public bool HeavyDigits;
        public bool ShowDayPart = true;
        public bool UppercaseHeading = true;
        public bool ShowSeconds;
        public bool UseWindowsContrast = true;
        public bool Celsius;
        public bool SpeakWithSpace = true;
        public bool SpeakDayPart = true;
        public bool SpeakDate = true;
        public bool SpeakWeather;
        public int SpeechVolume = 100;
        public int SpeechRate = -2;
        public string Voice;

        internal static int Limit(int value, int min, int max)
        {
            return System.Math.Max(min, System.Math.Min(value, max));
        }

        internal string FontName
        {
            get { return Typeface == ClockTypeface.SegoeUI ? "Segoe UI" : Typeface.ToString(); }
        }
    }
}
