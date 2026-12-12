using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace BedsideClock
{
    internal sealed partial class ClockWindow
    {
        private Border testPanel;
        private TextBlock testStatus;
        private DateTimeOffset? testTime;
        private readonly Stopwatch testStepClock = new Stopwatch();
        private int testStep;

        private void ToggleTest()
        {
            if (testPanel != null)
            {
                EndTest();
                Refresh();
                return;
            }
            var controls = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Center };
            var group = new StackPanel { Margin = new Thickness(12, 6, 12, 9) };
            testStatus = new TextBlock { Text = "Test Mode", FontSize = 17, FontWeight = FontWeights.SemiBold,
                HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 2, 0, 4) };
            group.Children.Add(testStatus);
            group.Children.Add(controls);
            string[] labels = { "Morning", "Afternoon", "Evening", "Nighttime", "Fajr", "Zohar & Asar", "Maghrib & Isha" };
            for (int i = 0; i < labels.Length; i++)
            {
                int stage = i;
                controls.Children.Add(MakeButton(labels[i], delegate
                {
                    testStepClock.Reset();
                    ShowTestStep(stage);
                    Refresh();
                }));
            }
            controls.Children.Add(MakeButton("Hear time", SpeakTime));
            controls.Children.Add(MakeButton("Run full cycle", delegate
            {
                ShowTestStep(0);
                testStepClock.Restart();
                Refresh();
            }));
            controls.Children.Add(MakeButton("Return to live clock", delegate { EndTest(); Refresh(); }));
            testPanel = new Border { Child = group };
            testPanel.SetResourceReference(Border.BackgroundProperty, SystemColors.WindowBrushKey);
            testStatus.SetResourceReference(TextBlock.ForegroundProperty, SystemColors.WindowTextBrushKey);
            Grid.SetRow(testPanel, 1);
            clockLayout.Children.Add(testPanel);
            Focus();
        }

        private void ShowTestStep(int step)
        {
            StopAdhan();
            testStep = step;
            if (step < 4)
            {
                int[] hours = { settings.Morning, settings.Afternoon, settings.Evening, settings.Night };
                DateTimeOffset now = Now();
                testTime = new DateTimeOffset(now.Year, now.Month, now.Day, hours[step], 15, 0, now.Offset);
                testStatus.Text = "Test Mode  ·  " + PartAt(testTime.Value);
                return;
            }
            int index = step - 4;
            testTime = today[index].At;
            testStatus.Text = "Test Mode  ·  " + PrayerHeading(index);
            int volume = Volume(index);
            PlayAdhan(volume > 0 ? volume : 25, PrayerHeading(index));
        }

        private void AdvanceTestCycle()
        {
            if (!testStepClock.IsRunning || testStepClock.Elapsed.TotalSeconds < (testStep < 4 ? 2 : 5))
                return;
            if (testStep == 6)
            {
                StopAdhan();
                testStepClock.Reset();
                testTime = null;
                testStatus.Text = "Test cycle complete";
                return;
            }
            ShowTestStep(testStep + 1);
            testStepClock.Restart();
        }

        private void EndTest()
        {
            if (testPanel == null)
                return;
            testStepClock.Reset();
            testTime = null;
            StopAdhan();
            clockLayout.Children.Remove(testPanel);
            testPanel = null;
            testStatus = null;
            Focus();
        }
    }
}
