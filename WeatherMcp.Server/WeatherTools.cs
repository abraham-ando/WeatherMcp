using System.ComponentModel;
using ModelContextProtocol.Server;

namespace WeatherMcp.Server.Tools;

[McpServerToolType]
public class WeatherTools
{
    private static readonly Dictionary<string, WeatherData> CityWeatherData = new()
    {
        ["Seattle"] = new("Seattle", 58, "Rainy", 85),
        ["New York"] = new("New York", 72, "Partly Cloudy", 60),
        ["Los Angeles"] = new("Los Angeles", 78, "Sunny", 35),
        ["Chicago"] = new("Chicago", 65, "Windy", 55),
        ["Miami"] = new("Miami", 88, "Humid", 90),
        ["Denver"] = new("Denver", 55, "Clear", 25),
        ["London"] = new("London", 52, "Foggy", 75),
        ["Tokyo"] = new("Tokyo", 68, "Overcast", 70),
        ["Paris"] = new("Paris", 62, "Cloudy", 65),
        ["Sydney"] = new("Sydney", 75, "Sunny", 40)
    };

    [McpServerTool]
    [Description("Gets the current weather for a specified city. Returns temperature, conditions, and humidity.")]
    public string GetCurrentWeather(
        [Description("Name of the city to get weather for (e.g., Seattle, New York, London)")] string city)
    {
        if (string.IsNullOrWhiteSpace(city))
        {
            return "Error: City name is required.";
        }

        var normalizedCity = city.Trim();

        // Try exact match first
        if (CityWeatherData.TryGetValue(normalizedCity, out var weather))
        {
            return FormatWeatherResponse(weather);
        }

        // Try case-insensitive match
        var matchedCity = CityWeatherData.Keys
            .FirstOrDefault(c => c.Equals(normalizedCity, StringComparison.OrdinalIgnoreCase));

        if (matchedCity != null)
        {
            return FormatWeatherResponse(CityWeatherData[matchedCity]);
        }

        // Generate random weather for unknown cities
        var random = new Random();
        var conditions = new[] { "Sunny", "Cloudy", "Rainy", "Windy", "Clear", "Stormy" };
        var generatedWeather = new WeatherData(
            normalizedCity,
            random.Next(30, 95),
            conditions[random.Next(conditions.Length)],
            random.Next(20, 100)
        );

        return FormatWeatherResponse(generatedWeather);
    }

    [McpServerTool]
    [Description("Gets the weather forecast for the next 5 days for a specified city.")]
    public string GetWeatherForecast(
        [Description("Name of the city to get forecast for")] string city,
        [Description("Number of days to forecast (1-7, default is 5)")] int days = 5)
    {
        if (string.IsNullOrWhiteSpace(city))
        {
            return "Error: City name is required.";
        }

        days = Math.Clamp(days, 1, 7);
        var random = new Random(city.GetHashCode());
        var conditions = new[] { "Sunny", "Cloudy", "Rainy", "Windy", "Clear", "Partly Cloudy" };

        var forecasts = new List<string> { $"📅 {days}-Day Weather Forecast for {city}:", "" };

        for (int i = 0; i < days; i++)
        {
            var date = DateTime.Today.AddDays(i);
            var highTemp = random.Next(55, 90);
            var lowTemp = highTemp - random.Next(10, 20);
            var condition = conditions[random.Next(conditions.Length)];
            var precipitation = random.Next(0, 100);

            forecasts.Add($"  {date:ddd, MMM dd}: High {highTemp}°F / Low {lowTemp}°F - {condition} ({precipitation}% precip)");
        }

        return string.Join("\n", forecasts);
    }

    [McpServerTool]
    [Description("Compares weather between two cities.")]
    public string CompareWeather(
        [Description("First city to compare")] string city1,
        [Description("Second city to compare")] string city2)
    {
        if (string.IsNullOrWhiteSpace(city1) || string.IsNullOrWhiteSpace(city2))
        {
            return "Error: Both city names are required.";
        }

        var weather1 = GetWeatherDataForCity(city1);
        var weather2 = GetWeatherDataForCity(city2);

        var comparison = new List<string>
        {
            $"🌡️ Weather Comparison: {weather1.City} vs {weather2.City}",
            "",
            $"  {weather1.City}:",
            $"    Temperature: {weather1.Temperature}°F",
            $"    Conditions: {weather1.Conditions}",
            $"    Humidity: {weather1.Humidity}%",
            "",
            $"  {weather2.City}:",
            $"    Temperature: {weather2.Temperature}°F",
            $"    Conditions: {weather2.Conditions}",
            $"    Humidity: {weather2.Humidity}%",
            "",
            $"  Difference: {Math.Abs(weather1.Temperature - weather2.Temperature)}°F"
        };

        return string.Join("\n", comparison);
    }

    [McpServerTool]
    [Description("Lists all available cities with pre-configured weather data.")]
    public string ListAvailableCities()
    {
        var cities = CityWeatherData.Keys.OrderBy(c => c).ToList();
        return $"🌍 Available cities with weather data:\n  • {string.Join("\n  • ", cities)}\n\nNote: You can also query any other city for generated weather data.";
    }

    private static WeatherData GetWeatherDataForCity(string city)
    {
        var normalizedCity = city.Trim();

        var matchedCity = CityWeatherData.Keys
            .FirstOrDefault(c => c.Equals(normalizedCity, StringComparison.OrdinalIgnoreCase));

        if (matchedCity != null)
        {
            return CityWeatherData[matchedCity];
        }

        var random = new Random(normalizedCity.GetHashCode());
        var conditions = new[] { "Sunny", "Cloudy", "Rainy", "Windy", "Clear" };

        return new WeatherData(
            normalizedCity,
            random.Next(30, 95),
            conditions[random.Next(conditions.Length)],
            random.Next(20, 100)
        );
    }

    private static string FormatWeatherResponse(WeatherData weather)
    {
        var emoji = weather.Conditions.ToLower() switch
        {
            "sunny" or "clear" => "☀️",
            "cloudy" or "overcast" or "partly cloudy" => "☁️",
            "rainy" => "🌧️",
            "windy" => "💨",
            "foggy" => "🌫️",
            "humid" => "💧",
            "stormy" => "⛈️",
            _ => "🌤️"
        };

        return $"""
            {emoji} Current Weather in {weather.City}:
              Temperature: {weather.Temperature}°F ({ToCelsius(weather.Temperature):F1}°C)
              Conditions: {weather.Conditions}
              Humidity: {weather.Humidity}%
            """;
    }

    private static double ToCelsius(int fahrenheit) => (fahrenheit - 32) * 5.0 / 9.0;
}

public record WeatherData(string City, int Temperature, string Conditions, int Humidity);