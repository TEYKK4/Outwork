namespace Outwork.API.Domain.Exceptions;

// The user has used up an allowance (for example daily AI generation attempts); mapped to HTTP 429.
public class RateLimitExceededException(string message) : Exception(message);
