using System;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Microsoft.Win32;

namespace BedsideClock
{
    internal sealed partial class ClockWindow
    {
        private const string StartupName = "BedsideClock";
        private const string StartupKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private TextBlock settingsStatus;

        private void ShowSettings()
        {
            var dialog = new Window {
                Title = "Bedside Clock Settings", Owner = this,
                Width = Math.Min(720, SystemParameters.WorkArea.Width - 20),
                Height = Math.Min(720, SystemParameters.WorkArea.Height - 20),
                MinWidth = 340, MinHeight = 260, WindowStartupLocation = WindowStartupLocation.CenterOwner
            };
            var tabs = new TabControl { FontSize = 16 };
            var display = AddTab(tabs, "Display");
            var speech = AddTab(tabs, "Speech");
            var weather = AddTab(tabs, "Weather");
            var panel = AddTab(tabs, "Prayers");
            var windows = AddTab(tabs, "Windows");
            var basePanel = new DockPanel { Margin = new Thickness(12) };
            var footer = new StackPanel();
            DockPanel.SetDock(footer, Dock.Bottom);
            basePanel.Children.Add(footer);
            basePanel.Children.Add(tabs);
            dialog.Content = basePanel;
            var readDisplay = AddDisplaySettings(display);
            var readSpeech = AddSpeechSettings(speech);
            var readWeather = AddWeatherSettings(weather);
            AddHeading(display, "Day-part changes");
            var morning = AddHour(display, "Morning starts", 1, 11, settings.Morning);
            var afternoon = AddHour(display, "Afternoon starts", 11, 15, settings.Afternoon);
            var evening = AddHour(display, "Evening starts", 13, 22, settings.Evening);
            var night = AddHour(display, "Nighttime starts", 14, 23, settings.Night);
            var brightness = AddSlider(display, "Nighttime text intensity", 45, 100, settings.NightBrightness);
            var message = new TextBlock { FontSize = 15, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(4, 6, 4, 0) };
            AutomationProperties.SetLiveSetting(message, AutomationLiveSetting.Polite);
            footer.Children.Add(message);
            AddHeading(panel, "Jaffari prayer reminders");
            var now = Now();
            var source = new TextBlock {
                Text = timetableStatus + "\n" + now.ToString("dddd, MMMM d", English),
                FontSize = 15, Margin = new Thickness(0, 0, 0, 8), TextWrapping = TextWrapping.Wrap
            };
            panel.Children.Add(source);
            var enabled = new CheckBox[3];
            var volumes = new Slider[3];
            for (int i = 0; i < today.Length; i++)
            {
                var prayer = today[i];
                int index = i;
                var row = new WrapPanel { Margin = new Thickness(0, 3, 0, 3) };
                enabled[i] = new CheckBox {
                    Content = prayer.Name + "  ·  " + prayer.At.ToString("h:mm tt", English),
                    IsChecked = Enabled(i), MinWidth = 220, FontSize = 16, VerticalAlignment = VerticalAlignment.Center
                };
                volumes[i] = SliderFor(prayer.Name + " volume", 0, 100, Volume(i));
                volumes[i].Width = 125;
                var test = MakeButton("Test " + prayer.Name, delegate
                {
                    settingsStatus.Text = "Playing at " + (int)volumes[index].Value + "% volume.";
                    PlayAdhan((int)volumes[index].Value, PrayerHeading(index));
                });
                row.Children.Add(enabled[i]);
                row.Children.Add(volumes[i]);
                row.Children.Add(ValueLabel(volumes[i], "{0:0}%"));
                row.Children.Add(test);
                panel.Children.Add(row);
            }
            settingsStatus = new TextBlock { FontSize = 15, TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 7, 0, 5) };
            settingsStatus.Text = File.Exists(settings.AudioPath) ? "Adhan MP3 ready."
                : "Choose a local MP3 to enable adhan playback.";
            panel.Children.Add(settingsStatus);
            var audioButtons = new WrapPanel();
            audioButtons.Children.Add(MakeButton("Choose adhan MP3", delegate { ImportAdhan(dialog); }));
            audioButtons.Children.Add(MakeButton("Stop audio", delegate
            {
                StopAdhan();
                settingsStatus.Text = "Audio stopped.";
            }));
            panel.Children.Add(audioButtons);
            panel.Children.Add(MakeButton("Import yearly timetable CSV", delegate
            {
                if (ImportTimetable(dialog))
                    dialog.Close();
            }));

            var startup = new CheckBox { Content = "Start when I sign in to Windows", FontSize = 16,
                IsChecked = StartWithWindows(), Margin = new Thickness(0, 12, 0, 12) };
            windows.Children.Add(startup);

            var actions = new WrapPanel();
            var save = MakeButton("Save and return", delegate
            {
                int morningHour = (int)morning.SelectedValue;
                int afternoonHour = (int)afternoon.SelectedValue;
                int eveningHour = (int)evening.SelectedValue;
                int nightHour = (int)night.SelectedValue;
                if (morningHour >= afternoonHour || afternoonHour >= eveningHour || eveningHour >= nightHour)
                {
                    SetMessage(message, "Set morning, afternoon, evening, and nighttime in order.");
                    tabs.SelectedIndex = 0;
                    return;
                }
                var proposed = settings.Copy();
                proposed.Display = new DisplayPreferences();
                readDisplay(proposed.Display);
                readSpeech(proposed.Display);
                readWeather(proposed.Display);
                proposed.Fajr = enabled[0].IsChecked == true;
                proposed.ZuhrAsr = enabled[1].IsChecked == true;
                proposed.MaghribIsha = enabled[2].IsChecked == true;
                proposed.FajrVolume = (int)volumes[0].Value;
                proposed.ZuhrAsrVolume = (int)volumes[1].Value;
                proposed.MaghribIshaVolume = (int)volumes[2].Value;
                proposed.Morning = morningHour;
                proposed.Afternoon = afternoonHour;
                proposed.Evening = eveningHour;
                proposed.Night = nightHour;
                proposed.NightBrightness = (int)brightness.Value;
                try
                {
                    proposed.Save();
                    settings = proposed;
                    ApplyDisplayPreferences();
                    SetStartup(startup.IsChecked == true);
                    dialog.Close();
                }
                catch (IOException) { ShowSaveError(message); }
                catch (UnauthorizedAccessException) { ShowSaveError(message); }
                catch (System.Security.SecurityException) { ShowSaveError(message); }
            });
            save.IsDefault = true;
            actions.Children.Add(save);
            var cancel = MakeButton("Cancel", delegate { dialog.Close(); });
            cancel.IsCancel = true;
            actions.Children.Add(cancel);
            footer.Children.Add(actions);
            UpdateWeatherDisplay();
            dialog.ShowDialog();
            settingsStatus = null;
            weatherSettingsStatus = null;
            Focus();
            Refresh();
        }

        private Prayer[] LoadPrayerDay(DateTime day)
        {
            string name = "atlanta-" + day.Year + ".csv";
            string imported = Path.Combine(Settings.DirectoryPath, name);
            string bundled = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data", name);
            timetableStatus = "Calculated · Atlanta Jaffari Center online method";
            foreach (string path in new[] { imported, bundled })
            {
                if (!File.Exists(path))
                    continue;
                try
                {
                    using (var reader = File.OpenText(path))
                    {
                        var table = Timetable.Read(reader);
                        if (table.Year != day.Year)
                            continue;
                        timetableStatus = path == imported ? "Imported · " + day.Year + " Atlanta timetable"
                            : "Published · Jaffari Center of Atlanta " + day.Year;
                        return table.ForDate(day);
                    }
                }
                catch (InvalidDataException) { timetableStatus = "Calculated · timetable file could not be read"; }
                catch (IOException) { timetableStatus = "Calculated · timetable file could not be read"; }
                catch (UnauthorizedAccessException) { timetableStatus = "Calculated · timetable file could not be read"; }
            }
            return PrayerSchedule.ForDate(day);
        }

        private bool ImportTimetable(Window dialog)
        {
            var picker = new OpenFileDialog { Filter = "Timetable CSV (*.csv)|*.csv", CheckFileExists = true };
            if (picker.ShowDialog(dialog) != true)
                return false;
            try
            {
                if (new FileInfo(picker.FileName).Length > 100000)
                    throw new InvalidDataException("Choose a single-year timetable CSV under 100 KB.");
                string csv = File.ReadAllText(picker.FileName);
                int year;
                using (var reader = new StringReader(csv))
                    year = Timetable.Read(reader).Year;
                Directory.CreateDirectory(Settings.DirectoryPath);
                string destination = Path.Combine(Settings.DirectoryPath, "atlanta-" + year + ".csv");
                string pending = destination + ".tmp";
                File.WriteAllText(pending, csv);
                if (File.Exists(destination))
                    File.Replace(pending, destination, null);
                else
                    File.Move(pending, destination);
                scheduleDate = DateTime.MinValue;
                return true;
            }
            catch (InvalidDataException ex) { settingsStatus.Text = ex.Message; }
            catch (IOException ex) { settingsStatus.Text = ex.Message; }
            catch (UnauthorizedAccessException) { settingsStatus.Text = "Could not save the timetable on this PC."; }
            return false;
        }

        private void ImportAdhan(Window dialog)
        {
            var picker = new OpenFileDialog { Filter = "MP3 audio (*.mp3)|*.mp3", CheckFileExists = true };
            if (picker.ShowDialog(dialog) != true)
                return;
            try
            {
                StopAdhan();
                player.Close();
                audioSource = null;
                Directory.CreateDirectory(Settings.DirectoryPath);
                if (!String.Equals(picker.FileName, Settings.ImportedAdhan, StringComparison.OrdinalIgnoreCase))
                {
                    string pending = Settings.ImportedAdhan + ".tmp";
                    File.Copy(picker.FileName, pending, true);
                    if (File.Exists(Settings.ImportedAdhan))
                        File.Replace(pending, Settings.ImportedAdhan, null);
                    else
                        File.Move(pending, Settings.ImportedAdhan);
                }
                PreloadAudio();
                settingsStatus.Text = "Adhan imported. Use a Test button to check playback.";
            }
            catch (IOException) { settingsStatus.Text = "Could not copy the MP3."; }
            catch (UnauthorizedAccessException) { settingsStatus.Text = "Could not copy the MP3."; }
        }

        private static void ShowSaveError(TextBlock message)
        {
            SetMessage(message, "Could not save settings or the Windows startup preference.");
        }

        private static void SetMessage(TextBlock message, string text)
        {
            message.Text = text;
            var peer = System.Windows.Automation.Peers.UIElementAutomationPeer.FromElement(message);
            if (peer != null)
                peer.RaiseAutomationEvent(System.Windows.Automation.Peers.AutomationEvents.LiveRegionChanged);
        }

        private static bool StartWithWindows()
        {
            using (var key = Registry.CurrentUser.OpenSubKey(StartupKey))
                return key != null && key.GetValue(StartupName) != null;
        }

        private static void SetStartup(bool enabled)
        {
            if (!enabled && !StartWithWindows())
                return;
            using (var key = Registry.CurrentUser.CreateSubKey(StartupKey))
            {
                if (enabled)
                    key.SetValue(StartupName, "\"" + System.Reflection.Assembly.GetExecutingAssembly().Location + "\"");
                else
                    key.DeleteValue(StartupName, false);
            }
        }

        private static void AddHeading(Panel parent, string text)
        {
            var heading = new TextBlock { Text = text, FontSize = 22, FontWeight = FontWeights.SemiBold,
                TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 10, 0, 8) };
            AutomationProperties.SetHeadingLevel(heading, AutomationHeadingLevel.Level2);
            parent.Children.Add(heading);
        }

        private static ComboBox AddHour(Panel parent, string text, int first, int last, int selected)
        {
            var hours = new ComboBox { FontSize = 15, MinWidth = 115, HorizontalAlignment = HorizontalAlignment.Left };
            for (int hour = first; hour <= last; hour++)
                hours.Items.Add(new ComboBoxItem { Content = DateTime.Today.AddHours(hour).ToString("h:mm tt", English),
                    Tag = hour });
            hours.SelectedValuePath = "Tag";
            hours.SelectedValue = selected;
            AddRow(parent, text, hours);
            return hours;
        }

        private static void AddRow(Panel parent, string text, Control control, TextBlock value = null)
        {
            var row = new DockPanel { Margin = new Thickness(0, 3, 0, 3) };
            var label = new Label { Content = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap },
                Target = control, Width = 164, FontSize = 15 };
            AutomationProperties.SetLabeledBy(control, label);
            AutomationProperties.SetName(control, text);
            row.Children.Add(label);
            if (value != null)
            {
                DockPanel.SetDock(value, Dock.Right);
                row.Children.Add(value);
            }
            row.Children.Add(control);
            parent.Children.Add(row);
        }

        private static Slider SliderFor(string name, int min, int max, int value, int step = 5)
        {
            var slider = new Slider { Minimum = min, Maximum = max, Value = value,
                TickFrequency = step, SmallChange = step, LargeChange = step * 2, IsSnapToTickEnabled = true,
                MinHeight = 28, VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(8, 0, 8, 0) };
            AutomationProperties.SetName(slider, name);
            return slider;
        }

        private static Slider AddSlider(Panel panel, string name, int min, int max, int value, int step = 5, string format = "{0:0}%")
        {
            var slider = SliderFor(name, min, max, value, step);
            AddRow(panel, name, slider, ValueLabel(slider, format));
            return slider;
        }

        private static TextBlock ValueLabel(Slider slider, string format)
        {
            var text = new TextBlock { MinWidth = 48, VerticalAlignment = VerticalAlignment.Center };
            text.SetBinding(TextBlock.TextProperty, new System.Windows.Data.Binding("Value") { Source = slider, StringFormat = format });
            return text;
        }

        private static Button MakeButton(string text, Action action)
        {
            var button = new Button { Content = text, FontSize = 15, Padding = new Thickness(10, 5, 10, 5),
                Margin = new Thickness(3) };
            button.Click += delegate { action(); };
            return button;
        }
    }
}
