using System;
using System.Threading.Tasks;
using Xunit;
using Moq;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Application.DTOs;
using Domain.Exceptions;
using Infrastructure.Data;
using Infrastructure.Identity;

namespace Infrastructure.Tests.Identity;

public class IdentityServiceTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly IConfiguration _configuration;
    private readonly IdentityService _service;

    public IdentityServiceTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new ApplicationDbContext(options);
        
        // Mock token settings configurations
        var configMock = new Mock<IConfiguration>();
        configMock.Setup(c => c["Jwt:Key"]).Returns("SuperSecretKeyForJWTAuthThatMustBeLongAndSecure!12345");
        configMock.Setup(c => c["Jwt:Issuer"]).Returns("TestIssuer");
        configMock.Setup(c => c["Jwt:Audience"]).Returns("TestAudience");
        configMock.Setup(c => c["Jwt:DurationInMinutes"]).Returns("15");
        configMock.Setup(c => c["Jwt:RefreshTokenDurationInDays"]).Returns("7");

        _configuration = configMock.Object;
        _service = new IdentityService(_context, _configuration);
    }

    [Fact]
    public async Task RegisterAsync_Should_Create_User_With_Hashed_Password()
    {
        // Arrange
        var registerDto = new RegisterDto
        {
            Username = "test_user",
            Password = "Password123!",
            Role = "User"
        };

        // Act
        var result = await _service.RegisterAsync(registerDto);

        // Assert
        Assert.NotNull(result);
        Assert.NotNull(result.Token);
        Assert.NotNull(result.RefreshToken);

        var savedUser = await _context.Users.SingleOrDefaultAsync(u => u.Username == "test_user");
        Assert.NotNull(savedUser);
        Assert.NotEqual("Password123!", savedUser.PasswordHash); // Password must be hashed
        Assert.Contains(".", savedUser.PasswordHash); // Must contain salt separator
    }

    [Fact]
    public async Task RegisterAsync_Should_Throw_Exception_When_Username_Exists()
    {
        // Arrange
        var registerDto = new RegisterDto
        {
            Username = "duplicate_user",
            Password = "Password123!",
            Role = "User"
        };

        await _service.RegisterAsync(registerDto);

        // Act & Assert
        await Assert.ThrowsAsync<ValidationException>(() => _service.RegisterAsync(registerDto));
    }

    [Fact]
    public async Task LoginAsync_Should_Succeed_With_Valid_Credentials()
    {
        // Arrange
        var registerDto = new RegisterDto
        {
            Username = "auth_user",
            Password = "Password123!",
            Role = "User"
        };

        await _service.RegisterAsync(registerDto);

        var loginDto = new LoginDto
        {
            Username = "auth_user",
            Password = "Password123!"
        };

        // Act
        var result = await _service.LoginAsync(loginDto);

        // Assert
        Assert.NotNull(result);
        Assert.NotNull(result.Token);
        Assert.NotNull(result.RefreshToken);
    }

    [Fact]
    public async Task LoginAsync_Should_Throw_Exception_With_Invalid_Password()
    {
        // Arrange
        var registerDto = new RegisterDto
        {
            Username = "auth_user_2",
            Password = "Password123!",
            Role = "User"
        };

        await _service.RegisterAsync(registerDto);

        var loginDto = new LoginDto
        {
            Username = "auth_user_2",
            Password = "WrongPassword!"
        };

        // Act & Assert
        await Assert.ThrowsAsync<ValidationException>(() => _service.LoginAsync(loginDto));
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }
}
