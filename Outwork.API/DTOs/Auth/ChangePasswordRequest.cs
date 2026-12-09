using System.ComponentModel.DataAnnotations;

namespace Outwork.API.DTOs.Auth;

public record ChangePasswordRequest(
    [Required][MaxLength(128)] string CurrentPassword,
    [Required][MinLength(8)][MaxLength(128)] string NewPassword);
