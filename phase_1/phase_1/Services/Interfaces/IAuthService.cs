using phase_1.DTOs;
using phase_1.Models;

namespace phase_1.Services.Interfaces
{
    public interface IAuthService
    {
        Task<(bool Success, string Message)> RegisterAsync(RegisterRequest request);
        Task<(bool Success, string? Token, string? ErrorMessage)> LoginAsync(LoginRequest request);
        Task<bool> VerifyOtpAsync(VerifyOtpRequest request);
        string GenerateJwtToken(Users user);
    }
}
