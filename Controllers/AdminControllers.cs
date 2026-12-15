using dotnet_movie_api.Databace;
using dotnet_movie_api.Module;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

[ApiController]
[Authorize(Roles = "admin")]
[Route("api/[controller]")]
public class AdminControllers : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly IConfiguration _config;

    // ✅ Constructor
    public AdminControllers(AppDbContext context, IConfiguration config)
    {
        _context = context;
        _config = config;
    }

    // 🔐 👉 PUT YOUR METHOD HERE
    private string GenerateJwtToken(Admin admin)
    {
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, admin.Email!),
            new Claim("id", admin.Id.ToString()),
            new Claim("name", admin.Name ?? ""),
            new Claim("role", "admin")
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
    [HttpPost]
    public async Task<IActionResult> Create(Admin admin)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        if (string.IsNullOrWhiteSpace(admin.Password) || admin.Password.Length < 6)
            return BadRequest("Password must be at least 6 characters.");

        if (string.IsNullOrWhiteSpace(admin.Email))
            return BadRequest("Email is required.");

        admin.Email = admin.Email.Trim().ToLowerInvariant();
        admin.Role = "admin";
        var normalizedEmail = admin.Email;

        if (await _context.Admins.AnyAsync(a => a.Email != null && a.Email.ToLower() == normalizedEmail) ||
            await _context.Users.AnyAsync(user => user.Email != null && user.Email.ToLower() == normalizedEmail))
        {
            return Conflict("Email already exists.");
        }

        // 🔐 Hash password
        admin.Password = BCrypt.Net.BCrypt.HashPassword(admin.Password);

        _context.Admins.Add(admin);
        await _context.SaveChangesAsync();

        return Ok(new
        {
            admin.Id,
            admin.Name,
            admin.Email,
            admin.Role
        });
    }
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var admins = await _context.Admins
            .Select(admin => new
            {
                admin.Id,
                admin.Name,
                admin.Email,
                admin.Role
            })
            .ToListAsync();

        return Ok(admins);
    }
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var admin = await _context.Admins.FindAsync(id);

        if (admin == null)
            return NotFound();

        return Ok(new
        {
            admin.Id,
            admin.Name,
            admin.Email,
            admin.Role
        });
    }
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, UpdateAdminPasswordRequest request)
    {
        if (User.FindFirst("id")?.Value != id.ToString())
            return Forbid();

        var admin = await _context.Admins.FindAsync(id);

        if (admin == null)
            return NotFound();

        if (string.IsNullOrWhiteSpace(request.OldPassword) ||
            string.IsNullOrWhiteSpace(admin.Password) ||
            !BCrypt.Net.BCrypt.Verify(request.OldPassword, admin.Password))
            return BadRequest("Current password is incorrect.");

        if (string.IsNullOrWhiteSpace(request.NewPassword) || request.NewPassword.Length < 6)
            return BadRequest("Password must be at least 6 characters.");

        if (!string.IsNullOrWhiteSpace(request.Email))
        {
            var normalizedEmail = request.Email.Trim().ToLower();
            if (await _context.Admins.AnyAsync(other => other.Id != id &&
                    other.Email != null && other.Email.ToLower() == normalizedEmail) ||
                await _context.Users.AnyAsync(user =>
                    user.Email != null && user.Email.ToLower() == normalizedEmail))
                return Conflict("Email already exists.");

            admin.Email = normalizedEmail;
        }

        admin.Name = request.Name ?? admin.Name;

        admin.Password = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);

        await _context.SaveChangesAsync();

        return Ok(new
        {
            admin.Id,
            admin.Name,
            admin.Email,
            admin.Role
        });
    }
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var admin = await _context.Admins.FindAsync(id);

        if (admin == null)
            return NotFound();

        _context.Admins.Remove(admin);
        await _context.SaveChangesAsync();

        return Ok("Admin deleted successfully");
    }
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] AdminLoginRequest loginData)
    {
        if (string.IsNullOrWhiteSpace(loginData.Email) ||
            string.IsNullOrWhiteSpace(loginData.Password))
            return Unauthorized("Invalid email or password");

        var email = loginData.Email.Trim().ToLowerInvariant();
        var admin = await _context.Admins
            .FirstOrDefaultAsync(a => a.Email == email);

        if (admin == null)
            return Unauthorized("Invalid email or password");

        bool isValid = !string.IsNullOrWhiteSpace(admin.Password) &&
                       BCrypt.Net.BCrypt.Verify(loginData.Password, admin.Password);

        if (!isValid)
            return Unauthorized("Invalid email or password");

        var token = GenerateJwtToken(admin);

        return Ok(new
        {
            token,
            admin.Id,
            admin.Name,
            admin.Email,
            admin.Role
        });
    }

    public class UpdateAdminPasswordRequest
    {
        public string? Name { get; set; }
        public string? Email { get; set; }
        public string? OldPassword { get; set; }
        public string? NewPassword { get; set; }
    }

    public class AdminLoginRequest
    {
        public string? Email { get; set; }
        public string? Password { get; set; }
    }
}
