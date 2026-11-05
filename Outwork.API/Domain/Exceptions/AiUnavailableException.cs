namespace Outwork.API.Domain.Exceptions;

public class AiUnavailableException(string message, Exception? innerException = null)
    : Exception(message, innerException);
