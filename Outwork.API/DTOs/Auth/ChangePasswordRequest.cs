using System.ComponentModel.DataAnnotations;

namespace Outwork.API.DTOs.Auth;

public record ChangePasswordRequest(
    [Required] string CurrentPassword,
    [Required][MinLength(8)] string NewPassword);
