// AutomatedTaskService.cs
using System.Text.Json;

public class WeatherResponse
{
    public List<WeatherData>? List { get; set; }
}

public class WeatherData
{
    public Main? Main { get; set; }
    public List<Weather>? Weather { get; set; }
    public string? Dt_txt { get; set; }
}

public class Main
{
    public double Temp { get; set; }
    public double Feels_like { get; set; }
    public double Temp_min { get; set; }
    public double Temp_max { get; set; }
    public int Pressure { get; set; }
    public int Humidity { get; set; }
}

public class Weather
{
    public int Id { get; set; }
    public string? Main { get; set; }
    public string? Description { get; set; }
    public string? Icon { get; set; }
}

public class AutomatedTaskService : BackgroundService
{
    private readonly ILogger<AutomatedTaskService> _logger;
    private readonly HttpClient _httpClient;
    private readonly IServiceProvider _serviceProvider;

    public AutomatedTaskService(ILogger<AutomatedTaskService> logger, HttpClient httpClient, IServiceProvider serviceProvider)
    {
        _logger = logger;
        _httpClient = httpClient;
        _serviceProvider = serviceProvider;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Automated task service is starting.");
        
        while (!stoppingToken.IsCancellationRequested)
        {
            var pacificTime = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTimeOffset.Now, "Pacific Standard Time");
            var currentTime = pacificTime.TimeOfDay;
            var targetTime = new TimeSpan(7, 20, 0); // 7:20 AM
            
            _logger.LogInformation("Current Pacific Time: {time}", pacificTime);
            
            // Check if it's time to send the daily weather report
            if (ShouldSendDailyReport(currentTime, targetTime))
            {
                _logger.LogInformation("Sending daily weather report at: {time}", pacificTime);
                await SendDailyWeatherReport();
            }
            else
            {
                _logger.LogInformation("Waiting for next scheduled report time (7:20 AM Pacific)");
            }
            
            // Wait for 1 minute before checking again (to avoid missing the exact time)
            await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
        }
        _logger.LogInformation("Automated task service is stopping.");
    }

    private bool ShouldSendDailyReport(TimeSpan currentTime, TimeSpan targetTime)
    {
        // Check if current time is within 1 minute of target time (7:20 AM)
        var timeDifference = Math.Abs((currentTime - targetTime).TotalMinutes);
        return timeDifference <= 1; // Within 1 minute of 7:20 AM
    }

    private async Task SendDailyWeatherReport()
    {
        try
        {
            var url = "http://api.openweathermap.org/data/2.5/forecast?q=Terra Bella,CA,US&appid=c6491736fa3a9e7383c4e99cac65fc6d&cnt=1&units=imperial&lang=en";
            var httpResponse = await _httpClient.GetAsync(url);
            
            if (!httpResponse.IsSuccessStatusCode)
            {
                _logger.LogError("Weather API returned error: {StatusCode} - {ReasonPhrase}", httpResponse.StatusCode, httpResponse.ReasonPhrase);
                var errorContent = await httpResponse.Content.ReadAsStringAsync();
                _logger.LogError("Error response content: {ErrorContent}", errorContent);
                return;
            }
            
            var response = await httpResponse.Content.ReadAsStringAsync();
            if (string.IsNullOrEmpty(response))
            {
                _logger.LogError("No response content from the weather API");
                return;
            }
            
            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };
            
            var weatherResponse = JsonSerializer.Deserialize<WeatherResponse>(response, options);
            var weatherData = weatherResponse?.List?.FirstOrDefault();
            
            if (weatherData != null)
            {
                var weatherReport = BuildWeatherReport(weatherData);
                
                _logger.LogInformation("=== DAILY WEATHER REPORT FOR TERRA BELLA, CA ===");
                _logger.LogInformation("Date/Time: {DateTime}", weatherData.Dt_txt);
                
                if (weatherData.Main != null)
                {
                    _logger.LogInformation("Temperature: {Temp}°F", weatherData.Main.Temp);
                    _logger.LogInformation("Feels Like: {FeelsLike}°F", weatherData.Main.Feels_like);
                    _logger.LogInformation("Min Temperature: {TempMin}°F", weatherData.Main.Temp_min);
                    _logger.LogInformation("Max Temperature: {TempMax}°F", weatherData.Main.Temp_max);
                    _logger.LogInformation("Pressure: {Pressure} hPa", weatherData.Main.Pressure);
                    _logger.LogInformation("Humidity: {Humidity}%", weatherData.Main.Humidity);
                }
                
                if (weatherData.Weather != null && weatherData.Weather.Any())
                {
                    var weather = weatherData.Weather.First();
                    _logger.LogInformation("Weather Condition: {Main}", weather.Main);
                    _logger.LogInformation("Description: {Description}", weather.Description);
                    _logger.LogInformation("Weather Icon: {Icon}", weather.Icon);
                }
                
                _logger.LogInformation("=== END DAILY WEATHER REPORT ===");
                
                // Send email report
                await SendWeatherEmailAsync(weatherReport);
            }
            else
            {
                _logger.LogWarning("No weather data found in API response");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching daily weather report: {Message}", ex.Message);
        }
    }

    private string BuildWeatherReport(WeatherData weatherData)
    {
        var report = new System.Text.StringBuilder();
        report.AppendLine("=== WEATHER REPORT FOR TERRA BELLA, CA ===");
        report.AppendLine($"Date/Time: {weatherData.Dt_txt}");
        report.AppendLine();
        
        if (weatherData.Main != null)
        {
            report.AppendLine("TEMPERATURE INFORMATION:");
            report.AppendLine($"Current Temperature: {weatherData.Main.Temp}°F");
            report.AppendLine($"Feels Like: {weatherData.Main.Feels_like}°F");
            report.AppendLine($"Min Temperature: {weatherData.Main.Temp_min}°F");
            report.AppendLine($"Max Temperature: {weatherData.Main.Temp_max}°F");
            report.AppendLine($"Pressure: {weatherData.Main.Pressure} hPa");
            report.AppendLine($"Humidity: {weatherData.Main.Humidity}%");
            report.AppendLine();
        }
        
        if (weatherData.Weather != null && weatherData.Weather.Any())
        {
            var weather = weatherData.Weather.First();
            report.AppendLine("WEATHER CONDITIONS:");
            report.AppendLine($"Condition: {weather.Main}");
            report.AppendLine($"Description: {weather.Description}");
            report.AppendLine($"Icon Code: {weather.Icon}");
            report.AppendLine();
        }
        
        report.AppendLine($"Report generated at: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        report.AppendLine("=== END WEATHER REPORT ===");
        
        return report.ToString();
    }

    private async Task SendWeatherEmailAsync(string weatherReport)
    {
        try
        {
            using var scope = _serviceProvider.CreateScope();
            var emailService = scope.ServiceProvider.GetRequiredService<EmailService>();
            
            var success = await emailService.SendWeatherReportAsync(weatherReport);
            if (success)
            {
                _logger.LogInformation("Weather report email sent successfully");
            }
            else
            {
                _logger.LogWarning("Failed to send weather report email");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending weather report email");
        }
    }
}
