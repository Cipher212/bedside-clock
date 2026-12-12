using System;
using System.Speech.Synthesis;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace BedsideClock
{
    internal sealed partial class ClockWindow
    {
        private static readonly string[] ThemeNames = {
            "Daylight · blue and cream", "Night sky · navy and warm white",
            "High contrast · white on black", "High contrast · black on white",
            "High contrast · yellow on black", "High contrast · black on pale yellow",
            "Color-vision friendly · blue on white", "Color-vision friendly · grayscale"
        };

        private Action<DisplayPreferences> AddDisplaySettings(Panel display)
        {
            var current = settings.Display;
            AddHeading(display, "Appearance and low vision");
            var daytime = AddChoices(display, "Day colors", current.DayTheme, ThemeNames);
            var nighttime = AddChoices(display, "Night colors", current.NightTheme, ThemeNames);
            var contrast = AddCheck(display, "Follow Windows contrast theme when active", current.UseWindowsContrast);
            var font = AddChoices(display, "Clock font", current.Typeface, "Segoe UI", "Arial", "Verdana", "Consolas");
            var heavy = AddCheck(display, "Use heavier time digits", current.HeavyDigits);
            var headingSize = AddSlider(display, "Heading size", 60, 145, current.HeadingSize);
            var timeSize = AddSlider(display, "Time size", 60, 145, current.TimeSize);
            var amPmSize = AddSlider(display, "AM and PM size", 60, 145, current.AmPmSize);
            var dateSize = AddSlider(display, "Date size", 60, 145, current.DateSize);
            var dateStyle = AddChoices(display, "Date format", current.DateStyle,
                "December 11, 2026", "December 11", "Dec 11, 2026", "Hide date");
            var uppercase = AddCheck(display, "Use uppercase for the day heading", current.UppercaseHeading);
            var period = AddCheck(display, "Show morning, afternoon, evening, or nighttime", current.ShowDayPart);
            var seconds = AddCheck(display, "Show seconds", current.ShowSeconds);
            var sample = new TextBlock { FontSize = 25, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap,
                Padding = new Thickness(10), Margin = new Thickness(0, 8, 0, 8) };
            Action<bool> previewColors = night =>
            {
                var theme = (ClockTheme)(night ? nighttime.SelectedValue : daytime.SelectedValue);
                var colors = ClockPalette.Create(theme, night ? settings.NightBrightness : 100,
                    contrast.IsChecked == true && SystemParameters.HighContrast);
                sample.Background = colors.Background;
                sample.Foreground = colors.Heading;
                var typeface = (ClockTypeface)font.SelectedValue;
                sample.FontFamily = new FontFamily(typeface == ClockTypeface.SegoeUI ? "Segoe UI" : typeface.ToString());
                sample.FontWeight = heavy.IsChecked == true ? FontWeights.Bold : FontWeights.SemiBold;
                sample.Text = night ? "Friday nighttime    9:15 PM" : "Friday morning    9:15 AM";
            };
            var samples = new WrapPanel();
            samples.Children.Add(MakeButton("Preview day colors", delegate { previewColors(false); }));
            samples.Children.Add(MakeButton("Preview night colors", delegate { previewColors(true); }));
            samples.Children.Add(MakeButton("Reset appearance", delegate
            {
                var defaults = new DisplayPreferences();
                daytime.SelectedValue = defaults.DayTheme;
                nighttime.SelectedValue = defaults.NightTheme;
                contrast.IsChecked = defaults.UseWindowsContrast;
                font.SelectedValue = defaults.Typeface;
                heavy.IsChecked = defaults.HeavyDigits;
                headingSize.Value = defaults.HeadingSize;
                timeSize.Value = defaults.TimeSize;
                amPmSize.Value = defaults.AmPmSize;
                dateSize.Value = defaults.DateSize;
                dateStyle.SelectedValue = defaults.DateStyle;
                uppercase.IsChecked = defaults.UppercaseHeading;
                period.IsChecked = defaults.ShowDayPart;
                seconds.IsChecked = defaults.ShowSeconds;
                previewColors(false);
            }));
            display.Children.Add(samples);
            display.Children.Add(sample);
            previewColors(false);
            return options =>
            {
                options.DayTheme = (ClockTheme)daytime.SelectedValue;
                options.NightTheme = (ClockTheme)nighttime.SelectedValue;
                options.UseWindowsContrast = contrast.IsChecked == true;
                options.Typeface = (ClockTypeface)font.SelectedValue;
                options.HeavyDigits = heavy.IsChecked == true;
                options.HeadingSize = (int)headingSize.Value;
                options.TimeSize = (int)timeSize.Value;
                options.AmPmSize = (int)amPmSize.Value;
                options.DateSize = (int)dateSize.Value;
                options.DateStyle = (ClockDateStyle)dateStyle.SelectedValue;
                options.UppercaseHeading = uppercase.IsChecked == true;
                options.ShowDayPart = period.IsChecked == true;
                options.ShowSeconds = seconds.IsChecked == true;
            };
        }

        private Action<DisplayPreferences> AddSpeechSettings(Panel speech)
        {
            var current = settings.Display;
            AddHeading(speech, "Read the clock aloud");
            var shortcut = AddCheck(speech, "Speak the time when Space is pressed", current.SpeakWithSpace);
            var voice = new ComboBox { IsTextSearchEnabled = true, FontSize = 16, MinHeight = 32 };
            voice.Items.Add(new ComboBoxItem { Content = "Windows default voice", Tag = "" });
            try
            {
                using (var voices = new SpeechSynthesizer())
                {
                    foreach (var installed in voices.GetInstalledVoices())
                        if (installed.Enabled)
                            voice.Items.Add(new ComboBoxItem { Content = installed.VoiceInfo.Name, Tag = installed.VoiceInfo.Name });
                }
            }
            catch (InvalidOperationException) { }
            catch (NotSupportedException) { }
            voice.SelectedValuePath = "Tag";
            voice.SelectedValue = current.Voice ?? "";
            if (voice.SelectedIndex == -1)
                voice.SelectedIndex = 0;
            AddRow(speech, "Windows speech voice", voice);
            var volume = AddSlider(speech, "Speech volume", 0, 100, current.SpeechVolume);
            var speed = AddSlider(speech, "Speech speed", -10, 10, current.SpeechRate, 1, "{0:+0;-0;0}");
            var part = AddCheck(speech, "Read the part of day", current.SpeakDayPart);
            var when = AddCheck(speech, "Read the date", current.SpeakDate);
            var conditions = AddCheck(speech, "Read the weather when available", current.SpeakWeather);
            Action<DisplayPreferences> read = options =>
            {
                options.SpeakWithSpace = shortcut.IsChecked == true;
                options.Voice = (string)voice.SelectedValue;
                options.SpeechVolume = (int)volume.Value;
                options.SpeechRate = (int)speed.Value;
                options.SpeakDayPart = part.IsChecked == true;
                options.SpeakDate = when.IsChecked == true;
                options.SpeakWeather = conditions.IsChecked == true;
            };
            speech.Children.Add(MakeButton("Test speech", delegate
            {
                var sample = new DisplayPreferences { Weather = current.Weather, Celsius = current.Celsius };
                read(sample);
                SpeakTime(sample);
            }));
            return read;
        }

        private Action<DisplayPreferences> AddWeatherSettings(Panel weather)
        {
            var current = settings.Display;
            AddHeading(weather, "Suwanee weather");
            var style = AddChoices(weather, "Weather display", current.Weather,
                "Small symbol", "Symbol and temperature", "Symbol, temperature, and description", "Hide weather");
            var size = AddSlider(weather, "Symbol size", 25, 75, current.WeatherSize, 1, "{0:0}");
            var units = AddCheck(weather, "Use Celsius for temperature", current.Celsius);
            weatherSettingsStatus = new TextBlock { FontSize = 15, TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 8, 0, 0) };
            weather.Children.Add(weatherSettingsStatus);
            weather.Children.Add(new TextBlock { Text = "Hourly forecast from the National Weather Service.",
                FontSize = 15, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0) });
            return options =>
            {
                options.Weather = (WeatherDisplay)style.SelectedValue;
                options.WeatherSize = (int)size.Value;
                options.Celsius = units.IsChecked == true;
            };
        }

        private static StackPanel AddTab(TabControl tabs, string title)
        {
            var content = new StackPanel { Margin = new Thickness(14, 8, 14, 12) };
            tabs.Items.Add(new TabItem { Header = title, Content = new ScrollViewer {
                Content = content, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
            } });
            return content;
        }

        private static ComboBox AddChoices<T>(Panel parent, string label, T selected, params string[] values)
        {
            var choice = new ComboBox { FontSize = 15, MinHeight = 32 };
            for (int i = 0; i < values.Length; i++)
                choice.Items.Add(new ComboBoxItem {
                    Content = new TextBlock { Text = values[i], TextWrapping = TextWrapping.Wrap },
                    Tag = Enum.ToObject(typeof(T), i)
                });
            choice.SelectedValuePath = "Tag";
            choice.SelectedValue = selected;
            AddRow(parent, label, choice);
            return choice;
        }

        private static CheckBox AddCheck(Panel parent, string label, bool initial)
        {
            var check = new CheckBox { Content = new TextBlock { Text = label, TextWrapping = TextWrapping.Wrap },
                IsChecked = initial, FontSize = 16, MinHeight = 28, Margin = new Thickness(4, 2, 0, 2) };
            AutomationProperties.SetName(check, label);
            parent.Children.Add(check);
            return check;
        }
    }
}
