using System.ComponentModel.DataAnnotations;
using UserManagementAPI.Validation;

namespace UserManagementAPI.DTOs;

public class UserCreateDto
{
    [Required, NotEmptyOrWhitespace, MaxLength(100)]
    public string FirstName { get; set; } = default!;

    [Required, NotEmptyOrWhitespace, MaxLength(100)]
    public string LastName { get; set; } = default!

;
    [Required, EmailAddress, MaxLength(256)]
    public string Email { get; set; } = default!;

    [MaxLength(100)]
    public string? Department { get; set; }

    public bool IsActive { get; set; } = true;
}