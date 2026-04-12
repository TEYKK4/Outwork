namespace Outwork.API.DTOs.Auth;

public record AuthResponse(string Token, DateTime ExpiresAt);
