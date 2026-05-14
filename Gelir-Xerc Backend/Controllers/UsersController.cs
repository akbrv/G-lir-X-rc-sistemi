using Gelir_Xerc_Backend.Data;
using Gelir_Xerc_Backend.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;

namespace Gelir_Xerc_Backend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UsersController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IConfiguration _configuration;

        public UsersController(AppDbContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        // TƏHLÜKƏSİZLİK ÜÇÜN HELPER - int.TryParse ilə təhlükəsiz parse
        private int GetCurrentUserId()
        {
            var userIdClaim = User.FindFirst("userId")?.Value;
            return int.TryParse(userIdClaim, out var id) ? id : 0;
        }

        // TƏHLÜKƏSİZLİK: [Authorize] əlavə olundu, passwordhash qaytarılmır
        [Authorize]
        [HttpGet]
        public async Task<ActionResult<IEnumerable<UserProfileDto>>> GetUsers()
        {
            var users = await _context.Users.Select(u => new UserProfileDto
            {
                id = u.id,
                username = u.username,
                usersurname = u.usersurname,
                useremail = u.useremail,
                created_at = u.created_at
            }).ToListAsync();

            return Ok(users);
        }

        [HttpPost]
        public async Task<ActionResult<User>> PostUser(User user)
        {
            // ŞİFRƏ BOŞLUQ YOXLANIŞI
            if (string.IsNullOrWhiteSpace(user.passwordhash))
            {
                return BadRequest(new { message = "Şifrə boş ola bilməz!" });
            }

            // Şifrə uzunluq yoxlanışı
            if (user.passwordhash.Length < 6)
            {
                return BadRequest(new { message = "Şifrə ən azı 6 simvol olmalıdır!" });
            }

            var emailExists = await _context.Users.AnyAsync(u => u.useremail == user.useremail);
            if (emailExists)
            {
                return BadRequest(new { message = "Bu email ünvanı artıq istifadə olunub!" });
            }

            // Parolun null olmadığını yoxladıq və hash edirik
            user.passwordhash = BCrypt.Net.BCrypt.HashPassword(user.passwordhash);

            // Qeydiyyat tarixini avtomatik indiki vaxt olaraq təyin edirik
            user.created_at = DateTime.Now;
            user.isactive = true; // Yeni qeydiyyat avtomatik aktiv olsun

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            // Təhlükəsizlik: Qeydiyyatdan sonra şifrəni UI-a qaytarmaması üçün DTO qaytarırıq
            return Ok(new UserProfileDto
            {
                id = user.id,
                username = user.username,
                usersurname = user.usersurname,
                useremail = user.useremail,
                created_at = user.created_at
            });
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginDto loginData)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.useremail == loginData.email);

            // İstifadəçi və parol yoxlaması
            if (user == null || string.IsNullOrEmpty(user.passwordhash) || !BCrypt.Net.BCrypt.Verify(loginData.password, user.passwordhash))
            {
                return Unauthorized(new { message = "Email və ya şifrə səhvdir!" });
            }

            if (!user.isactive)
            {
                return Unauthorized(new { message = "Bu hesab aktiv deyil!" });
            }

            // --- JWT Token Yaradılması ---
            var jwtKey = _configuration["Jwt:Key"]
                ?? throw new InvalidOperationException("JWT açarı (Jwt:Key) konfiqurasiyada tapılmadı!");
            var issuer = _configuration["Jwt:Issuer"] ?? "GelirXercApp";
            var audience = _configuration["Jwt:Audience"] ?? "GelirXercUsers";

            var authClaims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, user.username ?? ""),
                new Claim(ClaimTypes.Email, user.useremail ?? ""),
                new Claim("userId", user.id.ToString()),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            };

            var authSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));

            var token = new JwtSecurityToken(
                issuer: issuer,
                audience: audience,
                expires: DateTime.Now.AddHours(3),
                claims: authClaims,
                signingCredentials: new SigningCredentials(authSigningKey, SecurityAlgorithms.HmacSha256)
            );

            return Ok(new
            {
                token = new JwtSecurityTokenHandler().WriteToken(token),
                username = user.username,
                usersurname = user.usersurname,
                userId = user.id
            });
        }

        // --- PROFİL ENDPOINT-İ ---
        [Authorize]
        [HttpGet("profile/{id}")]
        public async Task<ActionResult<UserProfileDto>> GetUserProfile(int id)
        {
            if (id != GetCurrentUserId())
            {
                return StatusCode(403, new { message = "Siz yalnız öz profilinizə baxa bilərsiniz!" });
            }

            var user = await _context.Users.FindAsync(id);

            if (user == null)
            {
                return NotFound(new { message = "İstifadəçi tapılmadı!" });
            }

            // Təhlükəsiz DTO-ya çeviririk (Şifrə kimi həssas məlumatlar bura daxil deyil)
            var userProfile = new UserProfileDto
            {
                id = user.id,
                username = user.username,
                usersurname = user.usersurname,
                useremail = user.useremail,
                created_at = user.created_at
            };

            return Ok(userProfile);
        }
    }
}