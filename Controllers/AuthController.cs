using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartLeaveManagement.API.Data;
using SmartLeaveManagement.API.DTOs.Auth;
using SmartLeaveManagement.API.Services;
using SmartLeaveManagement.API.Common;
using BCrypt.Net;
// FIX: Manager must see ALL employees, ignore ManagerId completely
namespace SmartLeaveManagement.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly IJwtTokenService _jwt;
        public AuthController(AppDbContext db, IJwtTokenService jwt)
        {
            _db = db;
            _jwt = jwt;
        }

        private static bool IsBcryptHash(string? hash)
        {
            if (string.IsNullOrWhiteSpace(hash)) return false;
            // BCrypt hashes typically start with $2a$, $2b$, or $2y$ and have length ~60
            return (hash.StartsWith("$2a$") || hash.StartsWith("$2b$") || hash.StartsWith("$2y$")) && hash.Length >= 60;
        }

        [HttpPost("register")]
        [AllowAnonymous]
        public async Task<ActionResult<RegisterResponseDto>> Register([FromBody] RegisterRequestDto request)
        {
            if (!ModelState.IsValid) 
                return BadRequest(ModelState);

            // Check if email already exists
            var existingUser = await _db.Users.FirstOrDefaultAsync(u => u.Email == request.Email);
            if (existingUser != null)
            {
                return BadRequest(new { error = "Email is already registered" });
            }

            // Hash the password securely using BCrypt
            string passwordHash;
            try
            {
                passwordHash = BCrypt.Net.BCrypt.HashPassword(request.Password);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "An error occurred while processing your registration" });
            }

            // Create new user with default Employee role and default manager assignment
            var newUser = new SmartLeaveManagement.API.Models.User
            {
                Email = request.Email,
                PasswordHash = passwordHash,
                FullName = request.FullName,
                Role = Roles.Employee, // Default role using constant
                ManagerId = DefaultValues.DefaultManagerId, // Automatically assign default manager
                CreatedAt = DateTime.UtcNow
            };

            try
            {
                _db.Users.Add(newUser);
                await _db.SaveChangesAsync();

                return Ok(new RegisterResponseDto
                {
                    UserId = newUser.Id,
                    Email = newUser.Email,
                    Role = newUser.Role,
                    Message = "User registered successfully. Please login with your credentials."
                });
            }
            catch (DbUpdateException ex)
            {
                // Handle constraint violations (e.g., duplicate email despite our check)
                if (ex.InnerException?.Message.Contains("duplicate") == true || 
                    ex.InnerException?.Message.Contains("Unique") == true)
                {
                    return BadRequest(new { error = "Email is already registered" });
                }
                return StatusCode(500, new { error = "An error occurred while registering the user" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "An unexpected error occurred during registration" });
            }
        }

        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<ActionResult<AuthResponseDto>> Login([FromBody] LoginRequestDto request)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == request.Email);
            if (user == null)
            {
                // avoid user enumeration timing leaks (optional: add small delay)
                await Task.Delay(50);
                return Unauthorized("Invalid credentials");
            }

            if (!IsBcryptHash(user.PasswordHash))
            {
                // Stored hash is not a valid BCrypt hash; treat as invalid credentials
                return Unauthorized("Invalid credentials");
            }

            bool valid;
            try
            {
                valid = BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash);
            }
            catch
            {
                // Any parsing/verification error should not bubble up
                return Unauthorized("Invalid credentials");
            }

            if (!valid)
            {
                return Unauthorized("Invalid credentials");
            }

            var token = _jwt.GenerateToken(user);
            return Ok(new AuthResponseDto
            {
                Token = token,
                Email = user.Email,
                Role = user.Role
            });
        }
    }
}
