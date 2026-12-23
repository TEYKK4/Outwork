namespace Outwork.Evaluation;

// Result is "answered", "timeout", "rate_limit", "provider_error" or "network_error".
public record CallAttempt(string Result, double Seconds, string? Error);
