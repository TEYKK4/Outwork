namespace Outwork.API.Domain.Exceptions;

// The AI provider answered, but the answer cannot be used as a workout plan
// (empty, blocked, not JSON or missing days/exercises). It is an upstream failure, not a bad request.
public class InvalidAiResponseException(string message, Exception? innerException = null)
    : Exception(message, innerException);
