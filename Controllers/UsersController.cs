using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using BCrypt.Net;
using posapp.Data;
using posapp.Dtos;
using posapp.Models;

namespace posapp.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly AppDbContext _db;
    public UsersController(AppDbContext db) => _db = db;

    [AllowAnonymous]
    [HttpPost]
    public async Task<IActionResult> Create(CreateUserDto dto)
    {
        if (!Enum.TryParse<UserRole>(dto.Role, true, out var role))
            return BadRequest("Role must be Admin or Cashier");

        if (_db.Users.Any(u => u.Username == dto.Username))
            return Conflict("Username already exists");

        var user = new User {
            Username = dto.Username,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
            Role = role,
            IsActive = true
        };
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        return Ok(new { user.Id, user.Username, user.Role });
    }
}
