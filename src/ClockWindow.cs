using System;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Speech.Synthesis;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace BedsideClock
{
    internal sealed partial class ClockWindow : Window
    {
        private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en-US");
        private readonly DispatcherTimer timer = new DispatcherTimer();
        private readonly MediaPlayer player = new MediaPlayer();
        private readonly TextBlock heading = Label(106, FontWeights.Bold);
        private readonly TextBlock time = Label(286, FontWeights.SemiBold);
        private readonly TextBlock amPm = Label(96, FontWeights.Bold);
        private readonly TextBlock date = Label(63, FontWeights.SemiBold);
        private readonly TextBlock status = Label(25, FontWeights.Normal);
        private readonly DateTimeOffset? preview;
        private Settings settings;
        private Prayer[] today;
        private DateTime scheduleDate;
        private DateTimeOffset?[] lastPlayed;
        private SpeechSynthesizer speaker;
        private bool playing;
        private bool canClose;
        private ClockTheme? renderedTheme;
        private bool renderedSystemContrast;
        private Color renderedSystemBackground;
        private Color renderedSystemText;
        private int renderedBrightness;
        private Viewbox header;
        private string activePrayer;
        private DateTimeOffset? prayerNoticeUntil;
        private string audioSource;
        private string defaultVoice;
        private string timetableStatus;
        private Grid clockLayout;

        [DllImport("kernel32.dll")]
        private static extern uint SetThreadExecutionState(uint flags);
        private const uint Continuous = 0x80000000;
        private const uint SystemAndDisplayRequired = 0x00000003;

        [STAThread]
        private static void Main(string[] args)
        {
            DateTimeOffset fixedTime;
            DateTimeOffset? preview = null;
            if (args.Length == 2 && args[0] == "--preview"
                && DateTimeOffset.TryParseExact(args[1], "yyyy-MM-ddTHH:mmzzz", English,
                    DateTimeStyles.None, out fixedTime))
                preview = fixedTime;
            bool firstInstance;
            using (var instance = new Mutex(true, @"Local\BedsideClock", out firstInstance))
            {
                if (firstInstance)
                {
                    var app = new Application();
                    var clock = new ClockWindow(preview);
                    app.SessionEnding += delegate { clock.canClose = true; };
                    app.Run(clock);
                }
            }
        }

        private ClockWindow(DateTimeOffset? previewTime)
        {
            preview = previewTime;
            string warning;
            settings = Settings.Load(out warning);
            lastPlayed = new[] {
                ReadOccurrence(settings.LastFajr), ReadOccurrence(settings.LastZuhrAsr),
                ReadOccurrence(settings.LastMaghribIsha)
            };
            Title = "Bedside Clock";
            Width = 1040;
            Height = 720;
            MinWidth = 560;
            MinHeight = 400;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = Brushes.Black;
            Content = BuildClock();
            ApplyDisplayPreferences();
            if (warning != null)
                status.Text = warning;
            player.MediaEnded += delegate { StopAdhan(); };
            player.MediaFailed += delegate
            {
                playing = false;
                audioSource = null;
                if (activePrayer != null)
                    prayerNoticeUntil = DateTimeOffset.UtcNow.AddSeconds(15);
                status.Text = "Adhan audio unavailable";
                if (settingsStatus != null)
                    settingsStatus.Text = "Windows could not play this file. Try another MP3.";
            };
            PreviewKeyDown += OnClockKey;
            Activated += delegate
            {
                if (!IsKeyboardFocusWithin)
                    Focus();
            };
            Closing += delegate(object sender, System.ComponentModel.CancelEventArgs args)
            {
                args.Cancel = !canClose;
            };
            Loaded += delegate
            {
                Focus();
                PreloadAudio();
                if (!preview.HasValue)
                    SetThreadExecutionState(Continuous | SystemAndDisplayRequired);
                timer.Start();
            };
            Closed += delegate
            {
                timer.Stop();
                weatherLifetime.Cancel();
                if (weatherService != null)
                    weatherService.Dispose();
                weatherLifetime.Dispose();
                player.Close();
                if (speaker != null)
                    speaker.Dispose();
                SetThreadExecutionState(Continuous);
            };
            timer.Interval = TimeSpan.FromMilliseconds(250);
            timer.Tick += delegate { Refresh(); };
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            WindowState = WindowState.Maximized;
            Topmost = !preview.HasValue;
            Refresh();
        }

        private UIElement BuildClock()
        {
            var face = new StackPanel { Width = 1370 };
            header = new Viewbox { Child = heading, Height = 145, MaxWidth = 1370,
                StretchDirection = StretchDirection.DownOnly };
            var digits = new StackPanel { Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center };
            digits.Children.Add(time);
            amPm.Margin = new Thickness(22, 0, 0, 34);
            amPm.VerticalAlignment = VerticalAlignment.Bottom;
            digits.Children.Add(amPm);
            face.Children.Add(header);
            face.Children.Add(new Viewbox { Child = digits, MaxWidth = 1370, StretchDirection = StretchDirection.DownOnly });
            var details = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
            details.Children.Add(date);
            AddWeather(details);
            face.Children.Add(new Viewbox { Child = details, MaxWidth = 1320, StretchDirection = StretchDirection.DownOnly });
            status.Margin = new Thickness(0, 22, 0, 0);
            face.Children.Add(status);
            clockLayout = new Grid();
            clockLayout.RowDefinitions.Add(new RowDefinition());
            clockLayout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            clockLayout.Children.Add(new Viewbox { Child = face, Margin = new Thickness(28, 18, 28, 18) });
            return clockLayout;
        }

        private void Refresh()
        {
            var now = Now();
            if (scheduleDate != now.Date)
            {
                today = LoadPrayerDay(now.Date);
                scheduleDate = now.Date;
            }
            if (!preview.HasValue)
                CheckPrayer(now);
            AdvanceTestCycle();
            if (DateTimeOffset.UtcNow >= prayerNoticeUntil)
                StopAdhan();
            var displayTime = testTime ?? now;
            string part = PartAt(displayTime);
            SetHeading(activePrayer ?? DayHeading(displayTime));
            SetText(time, displayTime.ToString(settings.Display.ShowSeconds ? "h:mm:ss" : "h:mm", English));
            SetText(amPm, displayTime.ToString("tt", English));
            SetText(date, displayTime.ToString(DateFormat(settings.Display.DateStyle), English));
            SetColors(part == "Nighttime");
            RefreshWeather(now);
        }

        private static void SetText(TextBlock block, string value)
        {
            if (block.Text != value)
                block.Text = value;
        }

        private void CheckPrayer(DateTimeOffset now)
        {
            for (int i = 0; i < today.Length; i++)
            {
                Prayer prayer = today[i];
                if (!prayer.IsDue(now, lastPlayed[i]))
                    continue;
                lastPlayed[i] = prayer.At;
                settings.LastFajr = WriteOccurrence(lastPlayed[0]);
                settings.LastZuhrAsr = WriteOccurrence(lastPlayed[1]);
                settings.LastMaghribIsha = WriteOccurrence(lastPlayed[2]);
                SaveSettings();
                if (Enabled(i) && Volume(i) > 0)
                {
                    EndTest();
                    PlayAdhan(Volume(i), PrayerHeading(i));
                }
            }
        }

        private DateTimeOffset Now()
        {
            return PrayerSchedule.InAtlanta(preview ?? DateTimeOffset.UtcNow);
        }

        private string PartAt(DateTimeOffset now)
        {
            return DayPart.At(now.DateTime, settings.Morning, settings.Evening, settings.Night, settings.Afternoon);
        }

        private string DayHeading(DateTimeOffset now)
        {
            string label = now.ToString("dddd", English);
            if (settings.Display.ShowDayPart)
                label += " " + PartAt(now);
            return settings.Display.UppercaseHeading ? label.ToUpperInvariant() : label;
        }

        private void SetHeading(string value)
        {
            if (heading.Text == value)
                return;
            heading.Text = value;
            var peer = UIElementAutomationPeer.FromElement(heading);
            if (peer != null && AutomationPeer.ListenerExists(AutomationEvents.LiveRegionChanged))
                peer.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        }

        private static string DateFormat(ClockDateStyle style)
        {
            if (style == ClockDateStyle.MonthAndDay) return "MMMM d";
            if (style == ClockDateStyle.Short) return "MMM d, yyyy";
            return "MMMM d, yyyy";
        }

        private void ApplyDisplayPreferences()
        {
            var options = settings.Display;
            var faceFont = new FontFamily(options.FontName);
            foreach (TextBlock label in new[] { heading, time, amPm, date, weatherText })
                label.FontFamily = faceFont;
            heading.FontSize = 106 * DisplayPreferences.Limit(options.HeadingSize, 60, 145) / 100.0;
            header.Height = heading.FontSize * 1.37;
            time.FontSize = 286 * DisplayPreferences.Limit(options.TimeSize, 60, 145) / 100.0;
            time.FontWeight = options.HeavyDigits ? FontWeights.Bold : FontWeights.SemiBold;
            amPm.FontSize = 96 * DisplayPreferences.Limit(options.AmPmSize, 60, 145) / 100.0;
            date.FontSize = 63 * DisplayPreferences.Limit(options.DateSize, 60, 145) / 100.0;
            bool showDate = options.DateStyle != ClockDateStyle.Hidden;
            date.Visibility = showDate ? Visibility.Visible : Visibility.Collapsed;
            weatherGroup.Margin = new Thickness(showDate ? 22 : 0, 0, 0, 0);
            weatherImage.Width = weatherImage.Height = DisplayPreferences.Limit(options.WeatherSize, 25, 75);
            weatherText.FontSize = weatherImage.Height * 0.78;
            AutomationProperties.SetLiveSetting(heading, AutomationLiveSetting.Polite);
            renderedTheme = null;
            nextWeatherDisplay = DateTimeOffset.MinValue;
        }

        private void SetColors(bool night)
        {
            ClockTheme theme = night ? settings.Display.NightTheme : settings.Display.DayTheme;
            int setting = night ? settings.NightBrightness : 100;
            bool systemContrast = settings.Display.UseWindowsContrast && SystemParameters.HighContrast;
            if (renderedTheme == theme && renderedBrightness == setting && renderedSystemContrast == systemContrast
                && (!systemContrast || (renderedSystemBackground == SystemColors.WindowColor
                    && renderedSystemText == SystemColors.WindowTextColor)))
                return;
            renderedTheme = theme;
            renderedBrightness = setting;
            renderedSystemContrast = systemContrast;
            if (systemContrast)
            {
                renderedSystemBackground = SystemColors.WindowColor;
                renderedSystemText = SystemColors.WindowTextColor;
            }
            var palette = ClockPalette.Create(theme, setting, systemContrast);
            foreach (TextBlock label in new[] { time, amPm, date, status, weatherText })
                label.Foreground = palette.Text;
            heading.Foreground = palette.Heading;
            Background = palette.Background;
            weatherInk = palette.Text;
            drawnIcon = null;
            nextWeatherDisplay = DateTimeOffset.MinValue;
        }

        private void OnClockKey(object sender, KeyEventArgs args)
        {
            if (args.IsRepeat)
                return;
            args.Handled = RunShortcut(args.Key, Keyboard.Modifiers);
        }

        private bool RunShortcut(Key key, ModifierKeys modifiers)
        {
            if (key == Key.Space && modifiers == ModifierKeys.None)
            {
                if (testPanel != null)
                    return false;
                if (activePrayer == null && settings.Display.SpeakWithSpace)
                    SpeakTime();
                return true;
            }
            if (modifiers != (ModifierKeys.Control | ModifierKeys.Shift))
                return false;
            switch (key)
            {
                case Key.S: ShowSettings(); break;
                case Key.T: ToggleTest(); break;
                case Key.X: StopAdhan(); break;
                case Key.Q:
                    canClose = true;
                    Close();
                    break;
                default: return false;
            }
            return true;
        }

        private void SpeakTime()
        {
            SpeakTime(settings.Display);
        }

        private void SpeakTime(DisplayPreferences options)
        {
            if (activePrayer != null)
                return;
            try
            {
                if (speaker == null)
                {
                    speaker = new SpeechSynthesizer();
                    defaultVoice = speaker.Voice.Name;
                }
                var now = testTime ?? Now();
                speaker.SpeakAsyncCancelAll();
                var voice = System.Linq.Enumerable.FirstOrDefault(speaker.GetInstalledVoices(),
                    item => item.Enabled && item.VoiceInfo.Name == options.Voice);
                if (voice != null)
                    speaker.SelectVoice(voice.VoiceInfo.Name);
                else if (speaker.Voice.Name != defaultVoice)
                    speaker.SelectVoice(defaultVoice);
                speaker.Rate = DisplayPreferences.Limit(options.SpeechRate, -10, 10);
                speaker.Volume = DisplayPreferences.Limit(options.SpeechVolume, 0, 100);
                string message = "It's " + now.ToString("h:mm tt", English) + ".";
                if (options.SpeakDayPart)
                    message = "It's " + PartAt(now) + ". " + message;
                if (options.SpeakDate)
                    message += " Today is " + now.ToString("dddd, MMMM d", English) + ".";
                if (options.SpeakWeather && options.Weather != WeatherDisplay.Hidden && currentWeather != null)
                {
                    message += " Suwanee forecast. " + currentWeather.Description + ".";
                    int? degrees = currentWeather.TemperatureValue(options.Celsius);
                    if (degrees.HasValue)
                        message += " " + degrees.Value + " degrees " + (options.Celsius ? "Celsius." : "Fahrenheit.");
                }
                speaker.SpeakAsync(message);
            }
            catch (Exception ex)
            {
                if (!(ex is InvalidOperationException || ex is ArgumentException || ex is NotSupportedException))
                    throw;
                status.Text = "Windows speech is unavailable on this PC.";
            }
        }

        private void PlayAdhan(int volume, string name)
        {
            StopAdhan();
            activePrayer = name;
            SetHeading(name);
            if (!PreloadAudio())
            {
                prayerNoticeUntil = DateTimeOffset.UtcNow.AddSeconds(15);
                status.Text = "Adhan audio unavailable";
                if (settingsStatus != null)
                    settingsStatus.Text = "Choose a local adhan MP3.";
                return;
            }
            if (speaker != null)
                speaker.SpeakAsyncCancelAll();
            player.Volume = Math.Max(0, Math.Min(100, volume)) / 100.0;
            player.Play();
            playing = true;
            status.Text = "";
        }

        private bool PreloadAudio()
        {
            string path = settings.AudioPath;
            if (!File.Exists(path))
                return false;
            if (audioSource != path)
            {
                player.Open(new Uri(path, UriKind.Absolute));
                audioSource = path;
            }
            return true;
        }

        private void StopAdhan()
        {
            if (activePrayer == null)
                return;
            if (playing)
            {
                player.Pause();
                player.Position = TimeSpan.Zero;
            }
            playing = false;
            activePrayer = null;
            prayerNoticeUntil = null;
            var now = testTime ?? Now();
            SetHeading(DayHeading(now));
        }

        private void SaveSettings()
        {
            try { settings.Save(); }
            catch (IOException) { status.Text = "Could not save settings to this PC."; }
            catch (UnauthorizedAccessException) { status.Text = "Could not save settings to this PC."; }
        }

        private bool Enabled(int index)
        {
            return index == 0 ? settings.Fajr : index == 1 ? settings.ZuhrAsr : settings.MaghribIsha;
        }

        private int Volume(int index)
        {
            return index == 0 ? settings.FajrVolume : index == 1 ? settings.ZuhrAsrVolume : settings.MaghribIshaVolume;
        }

        private static string PrayerHeading(int index)
        {
            return index == 0 ? "FAJR" : index == 1 ? "ZOHAR & ASAR" : "MAGHRIB & ISHA";
        }

        private static TextBlock Label(double size, FontWeight weight)
        {
            return new TextBlock { FontSize = size, FontWeight = weight, TextAlignment = TextAlignment.Center };
        }

        private static DateTimeOffset? ReadOccurrence(string value)
        {
            DateTimeOffset result;
            return DateTimeOffset.TryParseExact(value, "o", English, DateTimeStyles.None, out result)
                ? (DateTimeOffset?)result : null;
        }

        private static string WriteOccurrence(DateTimeOffset? occurrence)
        {
            return occurrence.HasValue ? occurrence.Value.ToString("o", English) : null;
        }
    }
}
