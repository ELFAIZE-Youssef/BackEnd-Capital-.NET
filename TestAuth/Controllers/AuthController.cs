using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using TestAuth.Data;
using TestAuth.Models;

namespace TestAuth.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IConfiguration _config;

        public AuthController(AppDbContext context, IConfiguration config)
        {
            _context = context;
            _config = config;
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] User login)
        {
            // Cherche par email uniquement
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == login.Email);
            if (user == null)
                return Unauthorized(new { message = "Invalid email or password" });

            // Hash du mot de passe entré
            var hashedInput = HashPassword(login.Password);

            // Compare les hash
            if (user.Password != hashedInput)
                return Unauthorized(new { message = "Invalid email or password" });


            if (string.Equals(user.Role, "prestataire", StringComparison.OrdinalIgnoreCase))
{
    // Exécution brute SQL (mission active OU CRA non signé)
    var sql = @"
SELECT u.Id
FROM Users u
INNER JOIN Profils p ON u.Id = p.UserId
LEFT JOIN ClientProfils cp ON cp.ProfilId = p.Id
LEFT JOIN Crats c ON c.AffectationId = cp.Id
WHERE u.Id = {0}
  AND (
        (cp.DateFin > GETDATE())   -- mission active
        OR (c.EstSigner = 0)       -- au moins un CRA non signé
      )";

    var result = await _context.Users
        .FromSqlRaw(sql, user.Id)
        .Select(u => u.Id)
        .FirstOrDefaultAsync();

    if (result == 0) // aucun enregistrement trouvé
        return Unauthorized(new { message = "Tu n'as pas une mission active ni de CRA à signer" });
}


            // Génération du token JWT
            var token = GenerateJwtToken(user);

            // Enregistrement du token (si besoin)
            user.Token = token;
            await _context.SaveChangesAsync();

            return Ok(new
            {
                id = user.Id,
                token,
                user = new
                {
                    name = user.Name,
                    role = user.Role
                }
            });



        }
        
        
        [HttpGet("check/{id}")]
        public async Task<IActionResult> CheckToken(int id)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == id);

            if (user == null)
                return NotFound(new { message = "User not found" });

            if (string.IsNullOrEmpty(user.Token))
                return Unauthorized(new { message = "No token found for user" });

            return Ok(new { token = user.Token });
        }
        private string GenerateJwtToken(User user)
        {
            var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
            var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
        new Claim("id", user.Id.ToString()), // 👈 AJOUTE ÇA
        new Claim(JwtRegisteredClaimNames.Sub, user.Email),
        new Claim("name", user.Name),
        new Claim(ClaimTypes.Role, user.Role),
        new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
    };

            var token = new JwtSecurityToken(
                claims: claims,
                expires: DateTime.UtcNow.AddHours(2),
                signingCredentials: credentials);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        [AllowAnonymous]
        [HttpGet("refresh-token/{id}")]
        public async Task<IActionResult> RefreshToken(int id)
        {
            var user = await _context.Users.FindAsync(id);

            if (user == null)
                return NotFound(new { message = "User not found" });

            var newToken = GenerateJwtToken(user);
            user.Token = newToken;

            await _context.SaveChangesAsync();

            return Ok(new { token = newToken });
        }
        [HttpDelete("logout/{id}")]
        public async Task<IActionResult> Logout(int id)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == id);
            if (user == null) return NotFound();

            user.Token = null;
            await _context.SaveChangesAsync();

            return Ok(new { message = "Déconnecté avec succès" });
        }
        private string HashPassword(string password)
        {
            using (var sha256 = SHA256.Create())
            {
                var bytes = Encoding.UTF8.GetBytes(password);
                var hash = sha256.ComputeHash(bytes);
                return Convert.ToBase64String(hash);
            }
        }

    }
}
