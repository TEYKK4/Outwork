using System.ComponentModel.DataAnnotations;

namespace Outwork.API.DTOs.Auth;

public record LoginRequest(
    [Required][EmailAddress][MaxLength(256)] string Email,
    [Required][MaxLength(128)] string Password
);
