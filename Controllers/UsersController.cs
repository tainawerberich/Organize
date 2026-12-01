using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Organize.Data;
using Organize.Extensions;
using Organize.Models;
using Organize.Services;

namespace Organize.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class UsersController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly PasswordHasher<User> _pwHasher = new PasswordHasher<User>();
        private readonly IAuthService _authService;

        public UsersController(AppDbContext db, IAuthService authService)
        {
            _db = db;
            _authService = authService;
        }

        // DTOs
        public record RegisterRequest(string Email, string Name, string Password);
        public record LoginRequest(string Email, string Password);
        public record UserResponse(int Id, string Email, string Name, DateTime CreatedAt);
        public record AuthResponse(int Id, string Email, string Name, string AccessToken, string RefreshToken, DateTime CreatedAt);

        private static UserResponse ToResponse(User u) => new UserResponse(u.Id, u.Email, u.Name, u.CreatedAt);

        // Um usuário só enxerga e altera a própria conta (evita listar e-mails de terceiros)
        [HttpGet]
        [Authorize]
        public async Task<ActionResult<IEnumerable<UserResponse>>> Get()
        {
            var userId = User.GetUserId();
            if (userId is null) return Unauthorized();

            return await _db.Users
                .Where(u => u.Id == userId.Value)
                .Select(u => new UserResponse(u.Id, u.Email, u.Name, u.CreatedAt))
                .ToListAsync();
        }

        [HttpGet("{id}")]
        [Authorize]
        public async Task<ActionResult<UserResponse>> Get(int id)
        {
            if (User.GetUserId() != id) return NotFound();
            var u = await _db.Users.FindAsync(id);
            if (u == null) return NotFound();
            return ToResponse(u);
        }

        [HttpPost("register")]
        public async Task<ActionResult<AuthResponse>> Register(RegisterRequest req)
        {
            var email = req.Email.Trim().ToLowerInvariant();
            if (await _db.Users.AnyAsync(u => u.Email.ToLower() == email))
            {
                return Conflict(new { message = "E-mail já cadastrado." });
            }

            var user = new User
            {
                Email = req.Email,
                Name = req.Name,
                CreatedAt = DateTime.UtcNow,
            };
            user.PasswordHash = _pwHasher.HashPassword(user, req.Password);
            _db.Users.Add(user);
            await _db.SaveChangesAsync();

            var accessToken = _authService.GenerateAccessToken(user);
            var refreshToken = _authService.GenerateRefreshToken();

            var refreshTokenEntity = new RefreshToken
            {
                UserId = user.Id,
                Token = refreshToken,
                Expires = DateTime.UtcNow.AddDays(7),
                CreatedAt = DateTime.UtcNow,
                CreatedByIp = GetIpAddress()
            };
            _db.RefreshTokens.Add(refreshTokenEntity);
            await _db.SaveChangesAsync();

            return CreatedAtAction(nameof(Get), new { id = user.Id }, 
                new AuthResponse(user.Id, user.Email, user.Name, accessToken, refreshToken, user.CreatedAt));
        }

        [HttpPost("login")]
        public async Task<ActionResult<AuthResponse>> Login(LoginRequest req)
        {
            var user = await _db.Users.SingleOrDefaultAsync(u => u.Email.ToLower() == req.Email.Trim().ToLower());
            if (user == null) return Unauthorized(new { message = "E-mail ou senha inválidos." });
            var result = _pwHasher.VerifyHashedPassword(user, user.PasswordHash, req.Password);
            if (result == PasswordVerificationResult.Failed) return Unauthorized(new { message = "E-mail ou senha inválidos." });

            var accessToken = _authService.GenerateAccessToken(user);
            var refreshToken = _authService.GenerateRefreshToken();

            var refreshTokenEntity = new RefreshToken
            {
                UserId = user.Id,
                Token = refreshToken,
                Expires = DateTime.UtcNow.AddDays(7),
                CreatedAt = DateTime.UtcNow,
                CreatedByIp = GetIpAddress()
            };
            _db.RefreshTokens.Add(refreshTokenEntity);
            await _db.SaveChangesAsync();

            return Ok(new AuthResponse(user.Id, user.Email, user.Name, accessToken, refreshToken, user.CreatedAt));
        }

        public record RefreshRequest(string AccessToken, string RefreshToken);
        public record RevokeRequest(string RefreshToken);

        [HttpPost("refresh")]
        public async Task<ActionResult<AuthResponse>> Refresh(RefreshRequest req)
        {
            var principal = _authService.GetPrincipalFromExpiredToken(req.AccessToken);
            var userId = principal?.GetUserId();
            if (userId is null) return Unauthorized(new { message = "Token inválido." });

            var stored = await _db.RefreshTokens
                .SingleOrDefaultAsync(r => r.Token == req.RefreshToken && r.UserId == userId.Value);
            if (stored == null || stored.IsRevoked || stored.Expires <= DateTime.UtcNow)
                return Unauthorized(new { message = "Refresh token inválido ou expirado." });

            var user = await _db.Users.FindAsync(userId.Value);
            if (user == null) return Unauthorized();

            // Rotação: revoga o token usado e emite um novo
            var newRefresh = _authService.GenerateRefreshToken();
            stored.IsRevoked = true;
            stored.RevokedAt = DateTime.UtcNow;
            stored.RevokedByIp = GetIpAddress();
            stored.ReplacedByToken = newRefresh;
            _db.RefreshTokens.Add(new RefreshToken
            {
                UserId = user.Id,
                Token = newRefresh,
                Expires = DateTime.UtcNow.AddDays(7),
                CreatedAt = DateTime.UtcNow,
                CreatedByIp = GetIpAddress()
            });
            await _db.SaveChangesAsync();

            return Ok(new AuthResponse(user.Id, user.Email, user.Name,
                _authService.GenerateAccessToken(user), newRefresh, user.CreatedAt));
        }

        [HttpPost("revoke")]
        [Authorize]
        public async Task<IActionResult> Revoke(RevokeRequest req)
        {
            var userId = User.GetUserId();
            if (userId is null) return Unauthorized();

            var stored = await _db.RefreshTokens
                .SingleOrDefaultAsync(r => r.Token == req.RefreshToken && r.UserId == userId.Value);
            if (stored == null) return NotFound();

            if (!stored.IsRevoked)
            {
                stored.IsRevoked = true;
                stored.RevokedAt = DateTime.UtcNow;
                stored.RevokedByIp = GetIpAddress();
                await _db.SaveChangesAsync();
            }
            return NoContent();
        }

        public record UpdateUserRequest(string Name, string Email);

        [HttpPut("{id}")]
        [Authorize]
        public async Task<IActionResult> Put(int id, UpdateUserRequest req)
        {
            if (User.GetUserId() != id) return NotFound();
            var u = await _db.Users.FindAsync(id);
            if (u == null) return NotFound();

            var email = req.Email.Trim().ToLowerInvariant();
            if (await _db.Users.AnyAsync(x => x.Id != id && x.Email.ToLower() == email))
                return Conflict(new { message = "E-mail já cadastrado." });

            u.Name = req.Name.Trim();
            u.Email = req.Email.Trim();
            await _db.SaveChangesAsync();
            return NoContent();
        }

        [HttpDelete("{id}")]
        [Authorize]
        public async Task<IActionResult> Delete(int id)
        {
            if (User.GetUserId() != id) return NotFound();
            var u = await _db.Users.FindAsync(id);
            if (u == null) return NotFound();
            try
            {
                _db.Users.Remove(u);
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // Projetos e transações do usuário usam exclusão restrita (RNF03)
                return Conflict(new { message = "Não é possível excluir a conta: há projetos ou transações vinculados." });
            }
            return NoContent();
        }

        private string GetIpAddress()
        {
            if (Request.Headers.ContainsKey("X-Forwarded-For"))
                return Request.Headers["X-Forwarded-For"].ToString().Split(',')[0];
            return HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";
        }
    }
}
