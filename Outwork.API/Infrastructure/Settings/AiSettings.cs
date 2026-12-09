namespace Outwork.API.Infrastructure.Settings;

public class AiSettings
{
    public string ApiKey { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;

    // Must stay below the reverse proxy read timeout (nginx default 60 s),
    // otherwise the proxy answers first and the API's 503 never reaches the user.
    public int TimeoutSeconds { get; set; } = 45;
}
