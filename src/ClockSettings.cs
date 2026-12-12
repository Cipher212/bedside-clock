using System;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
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
                Title = "Bedside Clock Settings", Owner = this, Width = 640, Height = 680,
                MinWidth = 500, MinHeight = 420, WindowStartupLocation = WindowStartupLocation.CenterOwner
            };
            var panel = new StackPanel { Margin = new Thickness(23) };
            dialog.Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            AddHeading(panel, "Jaffari prayer reminders");
            var now = Now();
            var source = new TextBlock {
                Text = timetableStatus + "\n" + now.ToString("dddd, MMMM d", English),
                FontSize = 15, Margin = new Thickness(0, 0, 0, 8)
            };
            panel.Children.Add(source);
            var enabled = new CheckBox[3];
            var volumes = new Slider[3];
            for (int i = 0; i < today.Length; i++)
            {
                var prayer = today[i];
                int index = i;
                var row = new DockPanel { Margin = new Thickness(0, 3, 0, 3) };
                enabled[i] = new CheckBox {
                    Content = prayer.Name + "  ·  " + prayer.At.ToString("h:mm tt", English),
                    IsChecked = Enabled(i), Width = 225, FontSize = 16, VerticalAlignment = VerticalAlignment.Center
                };
                volumes[i] = SliderFor(prayer.Name + " volume", 0, 100, Volume(i));
                var test = MakeButton("Test " + prayer.Name, delegate
                {
                    settingsStatus.Text = "Playing at " + (int)volumes[index].Value + "% volume.";
                    PlayAdhan((int)volumes[index].Value, PrayerHeading(index));
                });
                DockPanel.SetDock(test, Dock.Right);
                row.Children.Add(test);
                row.Children.Add(enabled[i]);
                row.Children.Add(volumes[i]);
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

            AddHeading(panel, "Clock display");
            var morning = AddHour(panel, "Morning starts", 1, 11, settings.Morning);
            var evening = AddHour(panel, "Evening starts", 13, 22, settings.Evening);
            var night = AddHour(panel, "Nighttime starts", 14, 23, settings.Night);
            var brightness = SliderFor("Nighttime brightness", 45, 100, settings.NightBrightness);
            AddRow(panel, "Nighttime brightness", brightness);
            var startup = new CheckBox { Content = "Start when I sign in to Windows", FontSize = 16,
                IsChecked = StartWithWindows(), Margin = new Thickness(0, 12, 0, 12) };
            panel.Children.Add(startup);

            var actions = new WrapPanel();
            var save = MakeButton("Save and return", delegate
            {
                int eveningHour = (int)evening.SelectedValue;
                int nightHour = (int)night.SelectedValue;
                if (nightHour <= eveningHour)
                {
                    settingsStatus.Text = "Choose a nighttime start after the evening start.";
                    settingsStatus.BringIntoView();
                    return;
                }
                settings.Fajr = enabled[0].IsChecked == true;
                settings.ZuhrAsr = enabled[1].IsChecked == true;
                settings.MaghribIsha = enabled[2].IsChecked == true;
                settings.FajrVolume = (int)volumes[0].Value;
                settings.ZuhrAsrVolume = (int)volumes[1].Value;
                settings.MaghribIshaVolume = (int)volumes[2].Value;
                settings.Morning = (int)morning.SelectedValue;
                settings.Evening = eveningHour;
                settings.Night = nightHour;
                settings.NightBrightness = (int)brightness.Value;
                try
                {
                    settings.Save();
                    SetStartup(startup.IsChecked == true);
                    dialog.Close();
                }
                catch (IOException) { ShowSaveError(); }
                catch (UnauthorizedAccessException) { ShowSaveError(); }
                catch (System.Security.SecurityException) { ShowSaveError(); }
            });
            save.IsDefault = true;
            actions.Children.Add(save);
            var cancel = MakeButton("Cancel", delegate { dialog.Close(); });
            cancel.IsCancel = true;
            actions.Children.Add(cancel);
            panel.Children.Add(actions);
            dialog.ShowDialog();
            settingsStatus = null;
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

        private void ShowSaveError()
        {
            settingsStatus.Text = "Could not save settings or the Windows startup preference.";
            settingsStatus.BringIntoView();
        }

        private static bool StartWithWindows()
        {
            using (var key = Registry.CurrentUser.OpenSubKey(StartupKey))
                return key != null && key.GetValue(StartupName) != null;
        }

        private static void SetStartup(bool enabled)
        {
            if (StartWithWindows() == enabled)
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
            parent.Children.Add(new TextBlock { Text = text, FontSize = 22, FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 10, 0, 8) });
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

        private static void AddRow(Panel parent, string text, Control control)
        {
            var row = new DockPanel { Margin = new Thickness(0, 3, 0, 3) };
            var label = new Label { Content = text, Target = control, Width = 190, FontSize = 15 };
            AutomationProperties.SetLabeledBy(control, label);
            row.Children.Add(label);
            row.Children.Add(control);
            parent.Children.Add(row);
        }

        private static Slider SliderFor(string name, int min, int max, int value)
        {
            var slider = new Slider { Minimum = min, Maximum = max, Value = value,
                TickFrequency = 5, IsSnapToTickEnabled = true, VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(8, 0, 8, 0) };
            AutomationProperties.SetName(slider, name);
            var tip = new ToolTip();
            tip.SetBinding(ContentControl.ContentProperty, new System.Windows.Data.Binding("Value") {
                Source = slider, StringFormat = "{0:0}%" });
            slider.ToolTip = tip;
            slider.AutoToolTipPlacement = System.Windows.Controls.Primitives.AutoToolTipPlacement.TopLeft;
            return slider;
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
