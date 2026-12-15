using dotnet_movie_api.Databace;
using dotnet_movie_api.Module;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using Microsoft.EntityFrameworkCore;
namespace dotnet_movie_api.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/[controller]")]
    public class UserController: ControllerBase 
    {
        

        private readonly AppDbContext _context;
        private readonly IConfiguration _config;

        public UserController(AppDbContext context, IConfiguration config)
        {
            _context = context;
            _config = config;
        }
        private string GenerateJwtToken(User user)
        {
            var claims = new[]
            {
        new Claim(JwtRegisteredClaimNames.Sub, user.Email!),
        new Claim("id", user.Id.ToString()),
        new Claim("role", "user")
    };

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));

            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _config["Jwt:Issuer"],
                audience: _config["Jwt:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddHours(2),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<IActionResult> Login(UserLoginRequest loginData)
        {
            if (string.IsNullOrWhiteSpace(loginData.Email) ||
                string.IsNullOrWhiteSpace(loginData.Password))
                return Unauthorized("Invalid credentials");

            var email = loginData.Email.Trim().ToLowerInvariant();
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Email == email);

            if (user == null)
                return Unauthorized("Invalid credentials");

            bool isValid = !string.IsNullOrWhiteSpace(loginData.Password) &&
                            !string.IsNullOrWhiteSpace(user.Password) &&
                            BCrypt.Net.BCrypt.Verify(loginData.Password, user.Password);

            if (!isValid)
                return Unauthorized("Invalid credentials");

            var token = GenerateJwtToken(user);

            return Ok(new
            {
                token,
                user.Id,
                user.Name,
                user.Email,
                user.Role
            });
        }

        // ✅ GET ALL USERS
        [HttpGet]
        [Authorize(Roles = "admin")]
        public async Task<IActionResult> GetAllUsers()
        {
            var users = await _context.Users
                .Select(u => new
                {
                    u.Id,
                    u.Name,
                    u.Email
                   // u.Password
                })
                .ToListAsync();

            return Ok(users);
        }

        // ✅ GET USER BY ID
        [HttpGet("{id}")]
        public async Task<IActionResult> GetUser(int id)
        {
            if (!CanAccessUser(id))
                return Forbid();

            var user = await _context.Users
                .Include(u => u.Bookings)
                .FirstOrDefaultAsync(u => u.Id == id);

            if (user == null)
                return NotFound("User not found");

            return Ok(new
            {
                user.Id,
                user.Name,
                user.Email,
                user.Role
            });
        }

        // ✅ CREATE USER
        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> CreateUser(UserRegistrationRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 6)
                return BadRequest("Password must be at least 6 characters.");

            if (string.IsNullOrWhiteSpace(request.Email))
                return BadRequest("Email is required.");

            var email = request.Email.Trim().ToLowerInvariant();
            var user = new User
            {
                Name = request.Name?.Trim(),
                Email = email,
                Password = request.Password,
                Role = "user"
            };

            if (await _context.Users.AnyAsync(existing => existing.Email != null &&
                    existing.Email.ToLower() == email) ||
                await _context.Admins.AnyAsync(admin =>
                    admin.Email != null && admin.Email.ToLower() == email))
                return Conflict("Email already exists.");

            user.Password = BCrypt.Net.BCrypt.HashPassword(user.Password);

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                user.Id,
                user.Name,
                user.Email,
                user.Role
            });
        }

        // ✅ UPDATE USER
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateUser(int id, UpdateUserPasswordRequest request)
        {
            if (!CanAccessUser(id))
                return Forbid();

            var user = await _context.Users.FindAsync(id);

            if (user == null)
                return NotFound("User not found");

            if (string.IsNullOrWhiteSpace(request.OldPassword) ||
                string.IsNullOrWhiteSpace(user.Password) ||
                !BCrypt.Net.BCrypt.Verify(request.OldPassword, user.Password))
                return BadRequest("Current password is incorrect.");

            if (string.IsNullOrWhiteSpace(request.NewPassword) || request.NewPassword.Length < 6)
                return BadRequest("Password must be at least 6 characters.");

            if (!string.IsNullOrWhiteSpace(request.Email))
            {
                var normalizedEmail = request.Email.Trim().ToLowerInvariant();
                if (await _context.Users.AnyAsync(other => other.Id != id &&
                        other.Email != null && other.Email.ToLower() == normalizedEmail) ||
                    await _context.Admins.AnyAsync(admin =>
                        admin.Email != null && admin.Email.ToLower() == normalizedEmail))
                    return Conflict("Email already exists.");

                user.Email = normalizedEmail;
            }

            user.Name = request.Name ?? user.Name;
            user.Password = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);

            await _context.SaveChangesAsync();

            return Ok(new
            {
                user.Id,
                user.Name,
                user.Email,
                user.Role
            });
        }

        // ✅ DELETE USER
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteUser(int id) 
        {
            if (!CanAccessUser(id))
                return Forbid();

            var user = await _context.Users.FindAsync(id);

            if (user == null)
                return NotFound("User not found");

            _context.Users.Remove(user);
            await _context.SaveChangesAsync();

            return Ok("User deleted successfully");
        }

        private bool CanAccessUser(int id) =>
            User.IsInRole("admin") || User.FindFirst("id")?.Value == id.ToString();
    }

    public class UpdateUserPasswordRequest
    {
        public string? Name { get; set; }
        public string? Email { get; set; }
        public string? OldPassword { get; set; }
        public string? NewPassword { get; set; }
    }

    public class UserLoginRequest
    {
        public string? Email { get; set; }
        public string? Password { get; set; }
    }
}
