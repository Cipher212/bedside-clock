using System;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Threading;
using System.Threading.Tasks;

namespace BedsideClock
{
    internal enum WeatherIcon { Sun, Moon, Cloud, PartlyCloudy, Rain, Snow, Storm, Fog, Wind, Unknown }

    [DataContract]
    internal sealed class WeatherPeriod
    {
        [DataMember(Name = "startTime")] public string Start { get; set; }
        [DataMember(Name = "endTime")] public string End { get; set; }
        [DataMember(Name = "isDaytime")] public bool IsDaytime { get; set; }
        [DataMember(Name = "temperature")] public double? Degrees { get; set; }
        [DataMember(Name = "temperatureUnit")] public string Unit { get; set; }
        [DataMember(Name = "shortForecast")] public string Description { get; set; }

        public int? TemperatureValue(bool celsius)
        {
            if (!Degrees.HasValue || Double.IsNaN(Degrees.Value) || Math.Abs(Degrees.Value) > 200
                || (Unit != "F" && Unit != "C"))
                return null;
            double value = Degrees.Value;
            if (celsius && Unit == "F")
                value = (value - 32) * 5 / 9;
            else if (!celsius && Unit == "C")
                value = value * 9 / 5 + 32;
            return (int)Math.Round(value, MidpointRounding.AwayFromZero);
        }

        public string Temperature(bool celsius)
        {
            int? value = TemperatureValue(celsius);
            return value.HasValue ? value.Value.ToString(CultureInfo.InvariantCulture) + (celsius ? "°C" : "°F") : "";
        }

        public WeatherIcon Icon
        {
            get
            {
                string text = (Description ?? "").ToLowerInvariant();
                if (text.Contains("thunder")) return WeatherIcon.Storm;
                if (text.Contains("snow") || text.Contains("sleet") || text.Contains("freezing") || text.Contains("ice pellets"))
                    return WeatherIcon.Snow;
                if (text.Contains("rain") || text.Contains("showers") || text.Contains("drizzle")) return WeatherIcon.Rain;
                if (text.Contains("fog") || text.Contains("haze") || text.Contains("smoke")) return WeatherIcon.Fog;
                if (text.Contains("partly cloudy") || text.Contains("partly sunny") || text.Contains("mostly sunny"))
                    return WeatherIcon.PartlyCloudy;
                if (text.Contains("cloud") || text.Contains("overcast")) return WeatherIcon.Cloud;
                if (text.Contains("wind") || text.Contains("breezy")) return WeatherIcon.Wind;
                if (text.Contains("sunny") || text.Contains("clear")) return IsDaytime ? WeatherIcon.Sun : WeatherIcon.Moon;
                return WeatherIcon.Unknown;
            }
        }
    }

    internal sealed class WeatherService : IDisposable
    {
        private const string Suwanee = "https://api.weather.gov/points/34.0512,-84.0707";
        private readonly HttpClient client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
        {
            Timeout = TimeSpan.FromSeconds(12),
            MaxResponseContentBufferSize = 1024 * 1024
        };
        private Uri hourly;

        public WeatherService()
        {
            client.DefaultRequestHeaders.UserAgent.ParseAdd("BedsideClock/1.1");
            client.DefaultRequestHeaders.Accept.ParseAdd("application/geo+json");
        }

        public async Task<WeatherPeriod[]> FetchAsync(CancellationToken token)
        {
            if (hourly == null)
            {
                using (var points = await GetAsync(new Uri(Suwanee), token).ConfigureAwait(false))
                {
                    var result = Read(points);
                    Uri address;
                    if (!Uri.TryCreate(result == null ? null : result.ForecastHourly, UriKind.Absolute, out address)
                        || address.Scheme != Uri.UriSchemeHttps || address.Host != "api.weather.gov"
                        || !address.IsDefaultPort || address.UserInfo.Length != 0
                        || !address.AbsolutePath.StartsWith("/gridpoints/", StringComparison.Ordinal)
                        || !address.AbsolutePath.EndsWith("/forecast/hourly", StringComparison.Ordinal))
                        throw new InvalidDataException("NWS did not return a Suwanee hourly forecast address.");
                    hourly = address;
                }
            }
            try
            {
                using (var forecast = await GetAsync(hourly, token).ConfigureAwait(false))
                    return ReadForecast(forecast);
            }
            catch (HttpRequestException)
            {
                hourly = null;
                throw;
            }
        }

        private async Task<Stream> GetAsync(Uri address, CancellationToken token)
        {
            using (var response = await client.GetAsync(address, token).ConfigureAwait(false))
            {
                response.EnsureSuccessStatusCode();
                byte[] bytes = await response.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
                return new MemoryStream(bytes, false);
            }
        }

        public static WeatherPeriod[] ReadForecast(Stream stream)
        {
            var result = Read(stream);
            return result == null || result.Periods == null ? new WeatherPeriod[0] : result.Periods;
        }

        public static WeatherPeriod At(WeatherPeriod[] periods, DateTimeOffset now)
        {
            if (periods == null)
                return null;
            foreach (WeatherPeriod period in periods)
            {
                DateTimeOffset start, end;
                if (period == null || String.IsNullOrWhiteSpace(period.Description) || period.Description.Length > 140
                    || !DateTimeOffset.TryParse(period.Start, CultureInfo.InvariantCulture, DateTimeStyles.None, out start)
                    || !DateTimeOffset.TryParse(period.End, CultureInfo.InvariantCulture, DateTimeStyles.None, out end))
                    continue;
                if (start <= now && now < end)
                    return period;
            }
            return null;
        }

        private static ForecastProperties Read(Stream stream)
        {
            var result = (ForecastResponse)new DataContractJsonSerializer(typeof(ForecastResponse)).ReadObject(stream);
            return result == null ? null : result.Properties;
        }

        public void Dispose()
        {
            client.Dispose();
        }

        [DataContract]
        private sealed class ForecastResponse
        {
            [DataMember(Name = "properties")] public ForecastProperties Properties { get; set; }
        }

        [DataContract]
        private sealed class ForecastProperties
        {
            [DataMember(Name = "forecastHourly")] public string ForecastHourly { get; set; }
            [DataMember(Name = "periods")] public WeatherPeriod[] Periods { get; set; }
        }
    }
}
