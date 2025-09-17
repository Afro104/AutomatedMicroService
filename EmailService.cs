using System.Net;
using System.Net.Mail;

public class EmailService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IConfiguration configuration, ILogger<EmailService> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<bool> SendWeatherReportAsync(string weatherReport)
    {
        try
        {
            var emailSettings = _configuration.GetSection("EmailSettings");
            var smtpServer = emailSettings["SmtpServer"];
            var smtpPort = int.Parse(emailSettings["SmtpPort"]!);
            var fromEmail = emailSettings["FromEmail"];
            var fromName = emailSettings["FromName"];
            var toEmail = emailSettings["ToEmail"];
            // Read password from environment variable or file
            string appPassword = Environment.GetEnvironmentVariable("GMAIL_APP_PASSWORD");
            
            if (string.IsNullOrEmpty(appPassword))
            {
                // Fallback to file for local development
                var passwordFilePath = Path.Combine(Directory.GetCurrentDirectory(), "gmail_app_password.txt");
                try
                {
                    appPassword = await File.ReadAllTextAsync(passwordFilePath);
                    appPassword = appPassword.Trim();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to read Gmail App Password from file: {FilePath}", passwordFilePath);
                    return false;
                }
            }

            if (string.IsNullOrEmpty(appPassword))
            {
                _logger.LogError("Gmail App Password not found in environment variable or file");
                return false;
            }

            using var smtpClient = new SmtpClient(smtpServer, smtpPort);
            smtpClient.EnableSsl = true;
            smtpClient.Credentials = new NetworkCredential(fromEmail, appPassword);

            var htmlBody = ConvertToHtml(weatherReport);
            
            var mailMessage = new MailMessage
            {
                From = new MailAddress(fromEmail!, fromName),
                Subject = $"Daily Weather Report - {DateTime.Now:yyyy-MM-dd}",
                Body = htmlBody,
                IsBodyHtml = true
            };

            mailMessage.To.Add(toEmail!);

            await smtpClient.SendMailAsync(mailMessage);
            _logger.LogInformation("Daily weather report email sent successfully to {Email}", toEmail);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send weather report email");
            return false;
        }
    }

    private string ConvertToHtml(string plainTextReport)
    {
        // Parse weather data from the plain text report
        var weatherData = ParseWeatherData(plainTextReport);
        
        var html = $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset='UTF-8'>
    <style>
        body {{
            font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif;
            background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
            margin: 0;
            padding: 20px;
            min-height: 100vh;
        }}
        .email-container {{
            background: rgba(255, 255, 255, 0.95);
            backdrop-filter: blur(10px);
            border-radius: 20px;
            box-shadow: 0 20px 40px rgba(0, 0, 0, 0.1);
            padding: 40px;
            max-width: 600px;
            margin: 0 auto;
            border: 1px solid rgba(255, 255, 255, 0.2);
        }}
        .header {{
            text-align: center;
            margin-bottom: 30px;
        }}
        .title {{
            font-size: 2.5rem;
            font-weight: 700;
            color: #2c3e50;
            margin-bottom: 10px;
            text-shadow: 2px 2px 4px rgba(0, 0, 0, 0.1);
        }}
        .location {{
            font-size: 1.2rem;
            color: #7f8c8d;
            font-weight: 500;
        }}
        .weather-icon {{
            font-size: 4rem;
            margin: 20px 0;
            text-align: center;
        }}
        .temperature {{
            font-size: 3rem;
            font-weight: 300;
            color: #2c3e50;
            margin: 20px 0;
            text-align: center;
            text-shadow: 2px 2px 4px rgba(0, 0, 0, 0.1);
        }}
        .description {{
            font-size: 1.3rem;
            color: #34495e;
            margin-bottom: 30px;
            text-align: center;
            text-transform: capitalize;
        }}
        .details-grid {{
            display: grid;
            grid-template-columns: repeat(2, 1fr);
            gap: 20px;
            margin-top: 30px;
        }}
        .detail-card {{
            background: rgba(255, 255, 255, 0.7);
            border-radius: 15px;
            padding: 20px;
            border: 1px solid rgba(255, 255, 255, 0.3);
            text-align: center;
        }}
        .detail-label {{
            font-size: 0.9rem;
            color: #7f8c8d;
            font-weight: 600;
            text-transform: uppercase;
            letter-spacing: 1px;
            margin-bottom: 8px;
        }}
        .detail-value {{
            font-size: 1.4rem;
            font-weight: 700;
            color: #2c3e50;
        }}
        .timestamp {{
            margin-top: 30px;
            font-size: 0.9rem;
            color: #95a5a6;
            font-style: italic;
            text-align: center;
        }}
        .outfit-section {{
            margin-top: 30px;
            background: rgba(255, 255, 255, 0.8);
            border-radius: 15px;
            padding: 25px;
            border: 1px solid rgba(255, 255, 255, 0.3);
        }}
        .outfit-title {{
            font-size: 1.4rem;
            font-weight: 700;
            color: #2c3e50;
            margin-bottom: 15px;
            text-align: center;
            display: flex;
            align-items: center;
            justify-content: center;
            gap: 10px;
        }}
        .outfit-recommendation {{
            font-size: 1.1rem;
            color: #34495e;
            text-align: center;
            line-height: 1.6;
            background: rgba(255, 255, 255, 0.6);
            padding: 15px;
            border-radius: 10px;
            border-left: 4px solid #667eea;
            margin-top: 10px;
        }}
        .outfit-icon {{
            font-size: 1.5rem;
            margin-right: 8px;
        }}
        @media (max-width: 600px) {{
            .details-grid {{
                grid-template-columns: 1fr;
            }}
        }}
    </style>
</head>
<body>
    <div class='email-container'>
        <div class='header'>
            <h1 class='title'>Daily Weather Report</h1>
            <p class='location'>Terra Bella, California</p>
        </div>
        
        <div class='weather-icon'>{weatherData.Icon}</div>
        <div class='temperature'>{weatherData.Temp}°F</div>
        <div class='description'>{weatherData.Description}</div>
        
        <div class='details-grid'>
            <div class='detail-card'>
                <div class='detail-label'>Feels Like</div>
                <div class='detail-value'>{weatherData.FeelsLike}°F</div>
            </div>
            <div class='detail-card'>
                <div class='detail-label'>Min Temp</div>
                <div class='detail-value'>{weatherData.TempMin}°F</div>
            </div>
            <div class='detail-card'>
                <div class='detail-label'>Max Temp</div>
                <div class='detail-value'>{weatherData.TempMax}°F</div>
            </div>
            <div class='detail-card'>
                <div class='detail-label'>Humidity</div>
                <div class='detail-value'>{weatherData.Humidity}%</div>
            </div>
            <div class='detail-card'>
                <div class='detail-label'>Pressure</div>
                <div class='detail-value'>{weatherData.Pressure} hPa</div>
            </div>
            <div class='detail-card'>
                <div class='detail-label'>Condition</div>
                <div class='detail-value'>{weatherData.Condition}</div>
            </div>
        </div>
        
        <div class='outfit-section'>
            <div class='outfit-title'>
                <span class='outfit-icon'>👕</span>
                Outfit Recommendation
            </div>
            <div class='outfit-recommendation'>
                {GetOutfitRecommendation(weatherData.Temp, weatherData.Condition, weatherData.IconCode)}
            </div>
        </div>
        
        <div class='timestamp'>Report generated at: {DateTime.Now:yyyy-MM-dd HH:mm:ss}</div>
    </div>
</body>
</html>";

        return html;
    }

    private EmailWeatherData ParseWeatherData(string plainTextReport)
    {
        // Default values
        var weatherData = new EmailWeatherData
        {
            Temp = 72,
            FeelsLike = 75,
            TempMin = 68,
            TempMax = 78,
            Humidity = 65,
            Pressure = 1013,
            Condition = "Clear",
            Description = "clear sky",
            Icon = "☀️",
            IconCode = "01d"
        };

        try
        {
            var lines = plainTextReport.Split('\n');
            foreach (var line in lines)
            {
                if (line.Contains("Current Temperature:"))
                {
                    var tempStr = line.Split(':')[1].Trim().Replace("°F", "");
                    if (double.TryParse(tempStr, out var temp))
                        weatherData.Temp = temp;
                }
                else if (line.Contains("Feels Like:"))
                {
                    var feelsStr = line.Split(':')[1].Trim().Replace("°F", "");
                    if (double.TryParse(feelsStr, out var feels))
                        weatherData.FeelsLike = feels;
                }
                else if (line.Contains("Min Temperature:"))
                {
                    var minStr = line.Split(':')[1].Trim().Replace("°F", "");
                    if (double.TryParse(minStr, out var min))
                        weatherData.TempMin = min;
                }
                else if (line.Contains("Max Temperature:"))
                {
                    var maxStr = line.Split(':')[1].Trim().Replace("°F", "");
                    if (double.TryParse(maxStr, out var max))
                        weatherData.TempMax = max;
                }
                else if (line.Contains("Humidity:"))
                {
                    var humidityStr = line.Split(':')[1].Trim().Replace("%", "");
                    if (int.TryParse(humidityStr, out var humidity))
                        weatherData.Humidity = humidity;
                }
                else if (line.Contains("Pressure:"))
                {
                    var pressureStr = line.Split(':')[1].Trim().Replace(" hPa", "");
                    if (int.TryParse(pressureStr, out var pressure))
                        weatherData.Pressure = pressure;
                }
                else if (line.Contains("Condition:"))
                {
                    weatherData.Condition = line.Split(':')[1].Trim();
                }
                else if (line.Contains("Description:"))
                {
                    weatherData.Description = line.Split(':')[1].Trim();
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to parse weather data, using defaults");
        }

        return weatherData;
    }

    private string GetOutfitRecommendation(double temp, string condition, string icon)
    {
        var random = new Random();
        
        // Check for special weather conditions first
        if (condition.ToLower().Contains("rain") || icon.Contains("09") || icon.Contains("10"))
        {
            var rainyOptions = new[]
            {
                "Rainy 🌧️: Raincoat, umbrella, and waterproof shoes.",
                "Rainy 🌧️: Waterproof jacket, rain boots, and a hat."
            };
            return rainyOptions[random.Next(rainyOptions.Length)];
        }
        
        if (condition.ToLower().Contains("snow") || icon.Contains("13"))
        {
            var snowyOptions = new[]
            {
                "Snowy ❄️: Heavy coat, boots, gloves, scarf, and thermal wear.",
                "Snowy ❄️: Winter parka, snow boots, mittens, and warm layers."
            };
            return snowyOptions[random.Next(snowyOptions.Length)];
        }

        // Temperature-based recommendations
        if (temp >= 100)
        {
            var options = new[] { "Tank top, shorts, sandals, sunglasses 😎", "Linen shirt, breathable shorts, flip-flops 🩴" };
            return options[random.Next(options.Length)];
        }
        if (temp >= 90)
        {
            var options = new[] { "T-shirt, athletic shorts, sneakers, cap 🧢", "Polo shirt, khaki shorts, running shoes 👟" };
            return options[random.Next(options.Length)];
        }
        if (temp >= 80)
        {
            var options = new[] { "Short-sleeve shirt, jeans, casual sneakers 👟", "Light dress or skirt, sandals 👗" };
            return options[random.Next(options.Length)];
        }
        if (temp >= 70)
        {
            var options = new[] { "Polo or henley, chinos, sneakers 👟", "Light blouse, leggings, casual flats 👡" };
            return options[random.Next(options.Length)];
        }
        if (temp >= 60)
        {
            var options = new[] { "Light jacket, T-shirt, jeans 👟", "Cardigan, long-sleeve top, trousers 👖" };
            return options[random.Next(options.Length)];
        }
        if (temp >= 50)
        {
            var options = new[] { "Hoodie + jeans, sneakers 👟", "Light sweater, jacket, and boots 👢" };
            return options[random.Next(options.Length)];
        }
        if (temp >= 40)
        {
            var options = new[] { "Coat + sweater, scarf, gloves 🧣🧤", "Puffer vest, long-sleeve shirt, jeans 👖" };
            return options[random.Next(options.Length)];
        }
        if (temp >= 30)
        {
            var options = new[] { "Winter coat, thermal shirt, boots ❄️", "Thick sweater, parka, gloves, beanie 🧥" };
            return options[random.Next(options.Length)];
        }
        if (temp >= 20)
        {
            var options = new[] { "Heavy winter coat, thermal layers, insulated boots 🥶", "Parka, scarf, thick gloves, earmuffs 🧤" };
            return options[random.Next(options.Length)];
        }
        
        var dangerousOptions = new[] { "Down jacket, ski mask, insulated pants, snow boots 🧊", "Thermal layers, parka, scarf, heavy gloves 🧤" };
        return dangerousOptions[random.Next(dangerousOptions.Length)];
    }
}

public class EmailWeatherData
{
    public double Temp { get; set; }
    public double FeelsLike { get; set; }
    public double TempMin { get; set; }
    public double TempMax { get; set; }
    public int Humidity { get; set; }
    public int Pressure { get; set; }
    public string Condition { get; set; } = "";
    public string Description { get; set; } = "";
    public string Icon { get; set; } = "";
    public string IconCode { get; set; } = "";
}
