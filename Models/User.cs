using System.ComponentModel.DataAnnotations;

namespace posapp.Models;

public enum UserRole { Admin, Cashier }

public class User
{
    public long Id { get; set; }

    [Required, MaxLength(64)]
    public string Username { get; set; } = default!;

    [Required]
    public string PasswordHash { get; set; } = default!;

    [Required]
    public UserRole Role { get; set; } = UserRole.Cashier;

    public bool IsActive { get; set; } = true;
}
