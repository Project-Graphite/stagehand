using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Threading;

namespace Stagehand
{
    sealed class WeatherReading
    {
        public double Temperature, High, Low;
        public string Condition = "";
        public List<HourForecast> Hours = new List<HourForecast>();
    }

    sealed class HourForecast
    {
        public DateTime Time;
        public double Temperature;
    }

    static class OpenMeteo
    {
        static readonly HttpClient client = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };

        public static string Describe(int code)
        {
            if (code == 0) return "Clear";
            if (code <= 2) return code == 1 ? "Mostly clear" : "Partly cloudy";
            if (code == 3) return "Overcast";
            if (code == 45 || code == 48) return "Fog";
            if (code >= 51 && code <= 57) return "Drizzle";
            if (code >= 61 && code <= 67 || code >= 80 && code <= 82) return "Rain";
            if (code >= 71 && code <= 77 || code == 85 || code == 86) return "Snow";
            return code >= 95 ? "Thunderstorm" : "Unknown";
        }

        public static async Task<List<Dictionary<string, object>>> SearchCitiesAsync(string query)
        {
            var url = "https://geocoding-api.open-meteo.com/v1/search?count=6&language=en&format=json&name=" + Uri.EscapeDataString(query);
            var response = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(await client.GetStringAsync(url));
            var results = response.TryGetValue("results", out var found) ? ((System.Collections.IEnumerable)found).Cast<Dictionary<string, object>>() : Enumerable.Empty<Dictionary<string, object>>();
            return results.Select(city => new Dictionary<string, object>
            {
                ["label"] = string.Join(", ", new[] { city["name"], city.TryGetValue("admin1", out var region) ? region : null, city.TryGetValue("country", out var country) ? country : null }.Where(part => part != null)),
                ["latitude"] = Convert.ToDouble(city["latitude"], CultureInfo.InvariantCulture),
                ["longitude"] = Convert.ToDouble(city["longitude"], CultureInfo.InvariantCulture)
            }).ToList();
        }

        public static async Task<WeatherReading> ForecastAsync(double latitude, double longitude)
        {
            var url = "https://api.open-meteo.com/v1/forecast?current=temperature_2m,weather_code&daily=temperature_2m_max,temperature_2m_min&hourly=temperature_2m&forecast_days=2&timezone=auto"
                      + "&latitude=" + latitude.ToString("0.####", CultureInfo.InvariantCulture) + "&longitude=" + longitude.ToString("0.####", CultureInfo.InvariantCulture);
            var response = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(await client.GetStringAsync(url));
            var current = (Dictionary<string, object>)response["current"];
            var daily = (Dictionary<string, object>)response["daily"];
            var hourly = (Dictionary<string, object>)response["hourly"];
            double First(string key) => Convert.ToDouble(((System.Collections.IList)daily[key])[0], CultureInfo.InvariantCulture);
            DateTime Local(object time) => DateTime.ParseExact((string)time, "yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture);
            var now = Local(current["time"]);
            var times = (System.Collections.IList)hourly["time"];
            var temperatures = (System.Collections.IList)hourly["temperature_2m"];
            return new WeatherReading
            {
                Temperature = Convert.ToDouble(current["temperature_2m"], CultureInfo.InvariantCulture),
                Condition = Describe(Convert.ToInt32(current["weather_code"], CultureInfo.InvariantCulture)),
                High = First("temperature_2m_max"),
                Low = First("temperature_2m_min"),
                Hours = Enumerable.Range(0, times.Count)
                    .Select(i => new HourForecast { Time = Local(times[i]), Temperature = Convert.ToDouble(temperatures[i], CultureInfo.InvariantCulture) })
                    .Where(hour => hour.Time > now).Take(4).ToList()
            };
        }
    }

    sealed class WeatherWatcher
    {
        readonly DispatcherTimer refresh = new DispatcherTimer { Interval = TimeSpan.FromMinutes(15) };
        double latitude, longitude;
        bool refreshing;

        public WeatherReading Current { get; private set; }

        public event Action Changed;

        public WeatherWatcher()
        {
            refresh.Tick += async (s, e) => await RefreshAsync();
        }

        public void Start(double latitude, double longitude)
        {
            if (refresh.IsEnabled && latitude == this.latitude && longitude == this.longitude) return;
            this.latitude = latitude;
            this.longitude = longitude;
            Current = null;
            refresh.Start();
            _ = RefreshAsync();
        }

        public void Stop()
        {
            refresh.Stop();
            Current = null;
        }

        async Task RefreshAsync()
        {
            if (refreshing) return;
            refreshing = true;
            try
            {
                Current = await OpenMeteo.ForecastAsync(latitude, longitude);
                Changed?.Invoke();
            }
            catch (Exception error) when (error is HttpRequestException || error is TaskCanceledException || error is InvalidOperationException || error is KeyNotFoundException)
            {
                Log.Write("weather: " + error.Message);
            }
            finally
            {
                refreshing = false;
            }
        }
    }
}
