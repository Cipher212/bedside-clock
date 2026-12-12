using System;
using System.Windows;
using System.Windows.Media;

namespace BedsideClock
{
    internal sealed class ClockPalette
    {
        public readonly Brush Background;
        public readonly Brush Text;
        public readonly Brush Heading;

        private ClockPalette(Brush background, Brush text, Brush heading)
        {
            Background = background;
            Text = text;
            Heading = heading;
        }

        public static ClockPalette Create(ClockTheme theme, int intensity, bool systemContrast)
        {
            if (systemContrast)
                return new ClockPalette(SystemColors.WindowBrush, SystemColors.WindowTextBrush, SystemColors.WindowTextBrush);
            Color start = Colors.Black;
            Color end = Colors.Black;
            Color text = Colors.White;
            Color heading = Colors.White;
            switch (theme)
            {
                case ClockTheme.Daylight:
                    start = Color.FromRgb(200, 230, 248);
                    end = Color.FromRgb(255, 246, 222);
                    text = Color.FromRgb(15, 36, 58);
                    heading = Color.FromRgb(14, 48, 76);
                    break;
                case ClockTheme.NightSky:
                    start = Color.FromRgb(5, 10, 25);
                    end = Color.FromRgb(12, 22, 42);
                    heading = Color.FromRgb(255, 245, 194);
                    break;
                case ClockTheme.BlackOnWhite:
                    start = end = Colors.White;
                    text = heading = Colors.Black;
                    break;
                case ClockTheme.YellowOnBlack:
                    text = heading = Color.FromRgb(255, 235, 84);
                    break;
                case ClockTheme.BlackOnYellow:
                    start = end = Color.FromRgb(255, 241, 152);
                    text = heading = Colors.Black;
                    break;
                case ClockTheme.BlueOnWhite:
                    start = end = Colors.White;
                    text = heading = Color.FromRgb(13, 44, 115);
                    break;
                case ClockTheme.Grayscale:
                    start = Color.FromRgb(18, 18, 18);
                    end = Color.FromRgb(45, 45, 45);
                    break;
            }
            Brush background = start == end ? (Brush)new SolidColorBrush(start) : new LinearGradientBrush(start, end, 80);
            return new ClockPalette(background, Dim(text, start, end, intensity), Dim(heading, start, end, intensity));
        }

        private static Brush Dim(Color text, Color start, Color end, int intensity)
        {
            for (int level = DisplayPreferences.Limit(intensity, 45, 100); level < 100; level++)
            {
                Color dimmed = Color.FromRgb(Mix(start.R, text.R, level), Mix(start.G, text.G, level), Mix(start.B, text.B, level));
                if (Contrast(dimmed, start) >= 4.5 && Contrast(dimmed, end) >= 4.5)
                    return new SolidColorBrush(dimmed);
            }
            return new SolidColorBrush(text);
        }

        private static byte Mix(byte from, byte to, int percentage)
        {
            return (byte)(from + (to - from) * percentage / 100);
        }

        internal static double Contrast(Color a, Color b)
        {
            double one = Luminance(a), other = Luminance(b);
            return (Math.Max(one, other) + 0.05) / (Math.Min(one, other) + 0.05);
        }

        private static double Luminance(Color color)
        {
            return 0.2126 * Linear(color.R) + 0.7152 * Linear(color.G) + 0.0722 * Linear(color.B);
        }

        private static double Linear(byte channel)
        {
            double value = channel / 255.0;
            return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
        }
    }
}
