using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using phase_1.Controllers;
using phase_1.Data;
using phase_1.DTOs;
using phase_1.Models;
using phase_1.Services;
using phase_1.Services.Interfaces;
using Xunit;

namespace phase_1.Tests;

public class AuthServiceTests
{
    private static IConfiguration BuildTestConfig() =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = "unit-test-super-secret-signing-key-32-chars!",
                ["Jwt:Issuer"] = "TestIssuer",
                ["Jwt:Audience"] = "TestAudience"
            })
            .Build();

    [Fact]
    public void GenerateJwtToken_SetsUtcExpiryOneHourAheadAndExpectedClaims()
    {
        var config = BuildTestConfig();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().Options;
        using var context = new ApplicationDbContext(options);
        var authService = new AuthService(config, context, new EmailService(config), NullLogger<AuthService>.Instance);

        var beforeUtc = DateTime.UtcNow;
        var tokenString = authService.GenerateJwtToken(new Users
        {
            Id = 15,
            Username = "vietdev",
            Name = "Hoang Quoc Viet",
            Role = "Admin"
        });
        var afterUtc = DateTime.UtcNow;

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(tokenString);
        Assert.InRange(jwt.ValidTo, beforeUtc.AddMinutes(59), afterUtc.AddMinutes(61));
        Assert.Equal("15", jwt.Claims.First(c => c.Type == ClaimTypes.NameIdentifier).Value);
        Assert.Equal("Admin", jwt.Claims.First(c => c.Type == ClaimTypes.Role).Value);
    }

    [Fact]
    public async Task AuthController_Login_DelegatesToAuthService_AndReturnsUnauthorizedOnFailure()
    {
        var authService = new Mock<IAuthService>();
        var userService = new Mock<IUserService>();
        authService.Setup(s => s.LoginAsync(It.IsAny<LoginRequest>()))
            .ReturnsAsync((false, null, "Invalid username or password."));

        var controller = new AuthController(authService.Object, userService.Object);
        var result = await controller.Login(new LoginRequest { Username = "u", Password = "bad" });

        Assert.IsType<UnauthorizedObjectResult>(result);
    }
}
