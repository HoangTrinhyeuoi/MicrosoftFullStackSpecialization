namespace UserManagementAPI.DTOs;

public record UserReadDto(
    Guid Id,
    string FirstName,
    string LastName,
    string Email,
    string? Department,
    bool IsActive,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc
);