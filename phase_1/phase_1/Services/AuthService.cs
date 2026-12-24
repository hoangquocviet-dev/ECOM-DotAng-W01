using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using phase_1.Data;
using phase_1.DTOs;
using phase_1.Models;
using phase_1.Services.Interfaces;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace phase_1.Services
{
    public class AuthService : IAuthService
    {
        private readonly IConfiguration _configuration;
        private readonly ApplicationDbContext _context;
        private readonly EmailService _emailService;
        private readonly ILogger<AuthService> _logger;

        public AuthService(
            IConfiguration configuration,
            ApplicationDbContext context,
            EmailService emailService,
            ILogger<AuthService> logger)
        {
            _configuration = configuration;
            _context = context;
            _emailService = emailService;
            _logger = logger;
        }

        public async Task<(bool Success, string Message)> RegisterAsync(RegisterRequest request)
        {
            var existingUser = await _context.Users.FirstOrDefaultAsync(u => u.Username == request.Username);
            if (existingUser != null)
            {
                return (false, "Username already exists.");
            }

            string hashedPassword = BCrypt.Net.BCrypt.HashPassword(request.Password);
            string otp = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();

            int? referredById = null;
            if (!string.IsNullOrEmpty(request.ReferralCode))
            {
                var referrer = await _context.Users.FirstOrDefaultAsync(u => u.ReferralCode == request.ReferralCode);
                if (referrer != null)
                {
                    referredById = referrer.Id;
                    referrer.RewardPoints += 50;
                }
            }

            string newReferralCode = request.Username.ToUpperInvariant() + RandomNumberGenerator.GetInt32(100, 1000).ToString();

            var user = new Users
            {
                Username = request.Username,
                PasswordHash = hashedPassword,
                Name = request.Name,
                Email = request.Email,
                Role = "User",
                OtpCode = otp,
                ReferralCode = newReferralCode,
                ReferredById = referredById,
                RewardPoints = referredById.HasValue ? 50 : 0
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            _emailService.SendVerificationEmail(request.Email, otp);
            _logger.LogInformation("Registered new user '{Username}'", user.Username);

            return (true, "Registration successful! Please check your email for the OTP code.");
        }

        public async Task<(bool Success, string? Token, string? ErrorMessage)> LoginAsync(LoginRequest request)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == request.Username);
            if (user == null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            {
                return (false, null, "Invalid username or password.");
            }

            if (user.IsLocked)
            {
                return (false, null, "Tài khoản của bạn đã bị khóa. Vui lòng liên hệ Admin.");
            }

            if (!user.IsEmailVerified)
            {
                return (false, null, "Please verify your email with the OTP code before logging in.");
            }

            var token = GenerateJwtToken(user);
            _logger.LogInformation("User #{UserId} logged in", user.Id);
            return (true, token, null);
        }

        public async Task<bool> VerifyOtpAsync(VerifyOtpRequest request)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == request.Email);
            if (user == null || string.IsNullOrEmpty(user.OtpCode) || user.OtpCode != request.OtpCode)
            {
                return false;
            }

            user.IsEmailVerified = true;
            user.OtpCode = string.Empty;
            await _context.SaveChangesAsync();
            return true;
        }

        public string GenerateJwtToken(Users user)
        {
            var jwtSettings = _configuration.GetSection("Jwt");
            var secretKey = jwtSettings["Key"];
            if (string.IsNullOrWhiteSpace(secretKey))
            {
                throw new InvalidOperationException("Jwt:Key is not configured.");
            }

            var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
            var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);
            var claims = new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.Name),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new Claim(ClaimTypes.Role, user.Role),
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Username)
            };

            var token = new JwtSecurityToken(
                issuer: jwtSettings["Issuer"],
                audience: jwtSettings["Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddHours(1),
                signingCredentials: credentials);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
