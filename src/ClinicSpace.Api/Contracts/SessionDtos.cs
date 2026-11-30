using System.ComponentModel.DataAnnotations;
using ClinicSpace.Api.Domain;

namespace ClinicSpace.Api.Contracts;

public sealed record LoginRequest(
    [Required, StringLength(254)] string? Email,
    [Required, StringLength(72)] string? Password);

public sealed record UserDto(int Id, string Name, string Email, RoleType Role);
public sealed record SessionDto(DateTime ExpiresAtUtc, UserDto User);