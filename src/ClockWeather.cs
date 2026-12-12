using System;
using System.IO;
using System.Net.Http;
using System.Runtime.Serialization;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace BedsideClock
{
    internal sealed partial class ClockWindow
    {
        private readonly CancellationTokenSource weatherLifetime = new CancellationTokenSource();
        private readonly Image weatherImage = new Image { Stretch = Stretch.Uniform };
        private readonly TextBlock weatherText = Label(35, FontWeights.SemiBold);
        private readonly StackPanel weatherGroup = new StackPanel { Orientation = Orientation.Horizontal, Visibility = Visibility.Collapsed };
        private WeatherService weatherService;
        private WeatherPeriod[] forecast;
        private WeatherPeriod currentWeather;
        private TextBlock weatherSettingsStatus;
        private WeatherIcon? drawnIcon;
        private Brush weatherInk;
        private DateTimeOffset nextWeatherFetch;
        private DateTimeOffset lastWeatherFetch;
        private DateTimeOffset nextWeatherDisplay;
        private bool fetchingWeather;

        private void AddWeather(Panel details)
        {
            weatherImage.VerticalAlignment = VerticalAlignment.Center;
            weatherText.VerticalAlignment = VerticalAlignment.Center;
            weatherText.Margin = new Thickness(10, 0, 0, 0);
            weatherGroup.VerticalAlignment = VerticalAlignment.Center;
            weatherGroup.Children.Add(weatherImage);
            weatherGroup.Children.Add(weatherText);
            details.Children.Add(weatherGroup);
        }

        private void RefreshWeather(DateTimeOffset now)
        {
            if (settings.Display.Weather == WeatherDisplay.Hidden)
            {
                weatherGroup.Visibility = Visibility.Collapsed;
                return;
            }
            if (IsLoaded && !preview.HasValue && !fetchingWeather && now >= nextWeatherFetch)
                FetchWeatherAsync();
            if (now < nextWeatherDisplay)
                return;
            nextWeatherDisplay = now.AddSeconds(15);
            currentWeather = now - lastWeatherFetch <= TimeSpan.FromHours(2) ? WeatherService.At(forecast, now) : null;
            UpdateWeatherDisplay();
        }

        private async void FetchWeatherAsync()
        {
            fetchingWeather = true;
            nextWeatherFetch = DateTimeOffset.UtcNow.AddMinutes(10);
            try
            {
                if (weatherService == null)
                    weatherService = new WeatherService();
                forecast = await weatherService.FetchAsync(weatherLifetime.Token);
                lastWeatherFetch = DateTimeOffset.UtcNow;
                nextWeatherFetch = lastWeatherFetch.AddMinutes(30);
            }
            catch (Exception ex)
            {
                if (!(ex is HttpRequestException || ex is SerializationException || ex is IOException
                    || ex is InvalidDataException || ex is OperationCanceledException
                    || ex is System.Xml.XmlException || ex is ObjectDisposedException))
                    throw;
            }
            finally
            {
                fetchingWeather = false;
                nextWeatherDisplay = DateTimeOffset.MinValue;
            }
        }

        private void UpdateWeatherDisplay()
        {
            var preferences = settings.Display;
            bool visible = currentWeather != null && preferences.Weather != WeatherDisplay.Hidden;
            weatherGroup.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
            if (weatherSettingsStatus != null)
                SetText(weatherSettingsStatus, visible ? "Latest Suwanee hourly forecast  ·  " + WeatherSummary(currentWeather, preferences)
                    : "The symbol appears when a current Suwanee forecast is available.");
            if (!visible)
                return;
            if (drawnIcon != currentWeather.Icon)
            {
                drawnIcon = currentWeather.Icon;
                weatherImage.Source = DrawWeather(drawnIcon.Value, weatherInk);
            }
            string summary = WeatherSummary(currentWeather, preferences);
            AutomationProperties.SetName(weatherImage, "Suwanee hourly forecast. " + summary);
            weatherGroup.ToolTip = "Suwanee hourly forecast  ·  " + summary;
            switch (preferences.Weather)
            {
                case WeatherDisplay.IconAndTemperature:
                    SetText(weatherText, currentWeather.Temperature(preferences.Celsius));
                    break;
                case WeatherDisplay.IconAndDescription:
                    SetText(weatherText, summary);
                    break;
                default:
                    SetText(weatherText, "");
                    break;
            }
            weatherText.Visibility = weatherText.Text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
        }

        private static string WeatherSummary(WeatherPeriod period, DisplayPreferences preferences)
        {
            string degrees = period.Temperature(preferences.Celsius);
            return degrees.Length == 0 ? period.Description : period.Description + " · " + degrees;
        }

        private static DrawingImage DrawWeather(WeatherIcon icon, Brush paint)
        {
            if (paint == null)
                paint = SystemColors.WindowTextBrush;
            const string cloud = "M8,21 C2,21 2,13 8,12 C11,4 22,6 24,13 C31,12 32,21 25,21 Z";
            string shape;
            switch (icon)
            {
                case WeatherIcon.Sun:
                    shape = "M24,16 A8,8 0 1 1 8,16 A8,8 0 1 1 24,16 M16,2 L16,5 M16,27 L16,30 M2,16 L5,16 M27,16 L30,16 M6,6 L9,9 M23,23 L26,26 M6,26 L9,23 M23,9 L26,6";
                    break;
                case WeatherIcon.Moon:
                    shape = "M24,5 C14,2 5,10 6,19 C7,28 19,31 25,23 C16,22 13,12 24,5 Z";
                    break;
                case WeatherIcon.PartlyCloudy:
                    shape = cloud + " M5,12 C2,7 7,2 12,4 C14,4 16,6 16,8 M5,3 L3,1 M1,9 L2,9";
                    break;
                case WeatherIcon.Rain:
                    shape = cloud + " M10,24 L8,29 M17,24 L15,29 M24,24 L22,29";
                    break;
                case WeatherIcon.Snow:
                    shape = cloud + " M8,26 L8,29 M15,26 L15,29 M22,26 L22,29";
                    break;
                case WeatherIcon.Storm:
                    shape = cloud + " M17,19 L13,25 L20,25 L15,31";
                    break;
                case WeatherIcon.Cloud:
                    shape = cloud;
                    break;
                case WeatherIcon.Fog:
                    shape = "M4,9 L24,9 M8,15 L28,15 M4,21 L24,21 M8,27 L28,27";
                    break;
                case WeatherIcon.Wind:
                    shape = "M3,10 L19,10 C23,10 23,4 19,4 M3,17 L27,17 C31,17 31,11 27,11 M6,24 L19,24 C24,24 24,30 19,30";
                    break;
                default:
                    shape = "M4,16 L28,16";
                    break;
            }
            var pen = new Pen(paint, 2.4) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round,
                LineJoin = PenLineJoin.Round };
            var drawing = new DrawingGroup();
            drawing.Children.Add(new GeometryDrawing(Brushes.Transparent, null, new RectangleGeometry(new Rect(0, 0, 32, 32))));
            drawing.Children.Add(new GeometryDrawing(null, pen, Geometry.Parse(shape)));
            return new DrawingImage(drawing);
        }
    }
}
