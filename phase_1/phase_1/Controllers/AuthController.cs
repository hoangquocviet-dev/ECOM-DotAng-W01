using Microsoft.AspNetCore.Mvc;
using phase_1.DTOs;
using phase_1.Services.Interfaces;

namespace phase_1.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly IUserService _userService;

        public AuthController(IAuthService authService, IUserService userService)
        {
            _authService = authService;
            _userService = userService;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequest request)
        {
            var (success, message) = await _authService.RegisterAsync(request);
            if (!success)
            {
                return BadRequest(message);
            }

            return Ok(message);
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            var (success, token, errorMessage) = await _authService.LoginAsync(request);
            if (!success)
            {
                return Unauthorized(errorMessage);
            }

            return Ok(new { Token = token });
        }

        [HttpPost("verify-otp")]
        public async Task<IActionResult> VerifyOtp([FromBody] VerifyOtpRequest request)
        {
            var verified = await _authService.VerifyOtpAsync(request);
            if (!verified)
            {
                return BadRequest("Invalid OTP or email.");
            }

            return Ok("OTP verified successfully!");
        }

        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request)
        {
            var success = await _userService.ForgotPasswordAsync(request);
            if (!success) return BadRequest("Email không tồn tại trong hệ thống.");
            return Ok("Mã OTP đã được gửi đến email của bạn.");
        }

        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request)
        {
            var success = await _userService.ResetPasswordAsync(request);
            if (!success) return BadRequest("OTP không hợp lệ hoặc email không tồn tại.");
            return Ok("Đặt lại mật khẩu thành công.");
        }
    }
}
