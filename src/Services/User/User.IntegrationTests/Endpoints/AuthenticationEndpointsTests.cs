
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using User.Domain.Dto.Login.Request;
using User.Domain.Dto.Login.Response;
using User.Domain.Dto.Register.Request;
using User.Domain.Entities;
using User.Domain.Enums;
using User.Domain.Interfaces.Services.Authentication.Register;
using User.Domain.Interfaces.UoW;
using User.Infrastructure.Context;
using User.IntegrationTests.Fixtures;

namespace User.IntegrationTests.Endpoints;

public sealed class AuthenticationEndpointsTests
    : IClassFixture<DatabaseFixture>, IAsyncLifetime
{
    private readonly DatabaseFixture _databaseFixture;

    private UserApiFactory _factory = null!;
    private HttpClient _client = null!;

    public AuthenticationEndpointsTests(DatabaseFixture databaseFixture)
    {
        _databaseFixture = databaseFixture;
    }

    public async Task InitializeAsync()
    {
        var connectionString =
            await _databaseFixture.CreateDatabaseAsync();

        _factory = new UserApiFactory(connectionString);

        _factory.ConfigureMigrations();

        _client = _factory.CreateClient();
    }

    public async Task DisposeAsync()
    {
        _client?.Dispose();

        if (_factory is not null)
            await _factory.DisposeAsync();
    }

    #region POST /auth/register/bidder

    [Fact]
    public async Task RegisterBidder_Should_ReturnOk_When_RequestIsValid()
    {
        // Arrange
        var request = CreateBidderRequest();

        // Act
        var response = await _client.PostAsJsonAsync(
            "/auth/register/bidder",
            request
        );

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<bool>();

        Assert.True(result);

        Assert.True(
            await UserExistsAsync(request.Document, request.Email)
        );
    }

    [Fact]
    public async Task RegisterBidder_Should_ReturnBadRequest_When_NameIsEmpty()
    {
        // Arrange
        var request = CreateBidderRequest(name: string.Empty);

        // Act
        var response = await _client.PostAsJsonAsync(
            "/auth/register/bidder",
            request
        );

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task RegisterBidder_Should_ReturnBadRequest_When_EmailIsEmpty()
    {
        // Arrange
        var request = CreateBidderRequest(email: string.Empty);

        // Act
        var response = await _client.PostAsJsonAsync(
            "/auth/register/bidder",
            request
        );

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task RegisterBidder_Should_ReturnBadRequest_When_BirthDateIsDefault()
    {
        // Arrange
        var request = CreateBidderRequest(
            birthDate: default(DateOnly)
        );

        // Act
        var response = await _client.PostAsJsonAsync(
            "/auth/register/bidder",
            request
        );

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task RegisterBidder_Should_ReturnBadRequest_When_DocumentIsEmpty()
    {
        // Arrange
        var request = CreateBidderRequest(document: string.Empty);

        // Act
        var response = await _client.PostAsJsonAsync(
            "/auth/register/bidder",
            request
        );

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task RegisterBidder_Should_ReturnBadRequest_When_CpfIsInvalid()
    {
        // Arrange
        var request = CreateBidderRequest(document: "12345678900");

        // Act
        var response = await _client.PostAsJsonAsync(
            "/auth/register/bidder",
            request
        );

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task RegisterBidder_Should_ReturnBadRequest_When_PasswordIsEmpty()
    {
        // Arrange
        var request = CreateBidderRequest(password: string.Empty);

        // Act
        var response = await _client.PostAsJsonAsync(
            "/auth/register/bidder",
            request
        );

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task RegisterBidder_Should_ReturnConflict_When_UserAlreadyExists()
    {
        // Arrange
        var request = CreateBidderRequest();

        var firstResponse = await _client.PostAsJsonAsync(
            "/auth/register/bidder",
            request
        );

        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);

        // Act
        var secondResponse = await _client.PostAsJsonAsync(
            "/auth/register/bidder",
            request
        );

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, secondResponse.StatusCode);
    }

    #endregion

    #region POST /auth/register/seller

    [Fact]
    public async Task RegisterSeller_Should_ReturnOk_When_RequestIsValid()
    {
        // Arrange
        var request = CreateSellerRequest();

        // Act
        var response = await _client.PostAsJsonAsync(
            "/auth/register/seller",
            request
        );

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<bool>();

        Assert.True(result);

        Assert.True(
            await UserExistsAsync(request.Document, request.Email)
        );
    }

    [Fact]
    public async Task RegisterSeller_Should_ReturnBadRequest_When_NameIsEmpty()
    {
        // Arrange
        var request = CreateSellerRequest(name: string.Empty);

        // Act
        var response = await _client.PostAsJsonAsync(
            "/auth/register/seller",
            request
        );

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task RegisterSeller_Should_ReturnBadRequest_When_EmailIsEmpty()
    {
        // Arrange
        var request = CreateSellerRequest(email: string.Empty);

        // Act
        var response = await _client.PostAsJsonAsync(
            "/auth/register/seller",
            request
        );

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task RegisterSeller_Should_ReturnBadRequest_When_BirthDateIsDefault()
    {
        // Arrange
        var request = CreateSellerRequest(
            birthDate: default(DateOnly)
        );

        // Act
        var response = await _client.PostAsJsonAsync(
            "/auth/register/seller",
            request
        );

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task RegisterSeller_Should_ReturnBadRequest_When_DocumentIsEmpty()
    {
        // Arrange
        var request = CreateSellerRequest(document: string.Empty);

        // Act
        var response = await _client.PostAsJsonAsync(
            "/auth/register/seller",
            request
        );

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task RegisterSeller_Should_ReturnBadRequest_When_CnpjIsInvalid()
    {
        // Arrange
        var request = CreateSellerRequest(document: "12345678000100");

        // Act
        var response = await _client.PostAsJsonAsync(
            "/auth/register/seller",
            request
        );

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task RegisterSeller_Should_ReturnBadRequest_When_PasswordIsEmpty()
    {
        // Arrange
        var request = CreateSellerRequest(password: string.Empty);

        // Act
        var response = await _client.PostAsJsonAsync(
            "/auth/register/seller",
            request
        );

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task RegisterSeller_Should_ReturnConflict_When_UserAlreadyExists()
    {
        // Arrange
        var request = CreateSellerRequest();

        var firstResponse = await _client.PostAsJsonAsync(
            "/auth/register/seller",
            request
        );

        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);

        // Act
        var secondResponse = await _client.PostAsJsonAsync(
            "/auth/register/seller",
            request
        );

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, secondResponse.StatusCode);
    }

    #endregion

    #region POST /auth/login
    [Fact]
    public async Task LoginAsync_WithValidCredentials_ShouldReturnOk()
    {
        // Arrange
        const string password = "Password@123";
        var profile = await CreateUserProfileAsync(password: password);

        var request = new RequestUserLoginDTO(
            profile.Email,
            password);

        // Act
        var response = await _client.PostAsJsonAsync("/auth/login", request);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ResponseUserLoginDTO>();

        Assert.NotNull(result);
        Assert.False(string.IsNullOrWhiteSpace(result.Token));
        Assert.False(string.IsNullOrWhiteSpace(result.RefreshToken));
        Assert.NotEqual(result.Token, result.RefreshToken);
    }

    [Theory]
    [InlineData("", "Password@123")]
    [InlineData("user@test.com", "")]
    [InlineData("", "")]
    public async Task LoginAsync_WithMissingCredentials_ShouldReturnBadRequest(
    string email,
    string password)
    {
        // Arrange
        var request = new RequestUserLoginDTO(email, password);

        // Act
        var response = await _client.PostAsJsonAsync("/auth/login", request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task LoginAsync_WithNonexistentUser_ShouldReturnUnauthorized()
    {
        // Arrange
        var request = new RequestUserLoginDTO(
            $"nonexistent-{Guid.NewGuid()}@test.com",
            "Password@123");

        // Act
        var response = await _client.PostAsJsonAsync("/auth/login", request);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task LoginAsync_WithIncorrectPassword_ShouldReturnUnauthorized()
    {
        // Arrange
        var profile = await CreateUserProfileAsync(password: "Password@123");

        var request = new RequestUserLoginDTO(
            profile.Email,
            "WrongPassword@123");

        // Act
        var response = await _client.PostAsJsonAsync("/auth/login", request);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
    #endregion

    #region Helpers

    private async Task<bool> UserExistsAsync(string document, string email)
    {
        using var scope = _factory.Services.CreateScope();

        var unitOfWork = scope.ServiceProvider
            .GetRequiredService<IUnitOfWork>();

        return await unitOfWork.UserRepository
            .ExistsByDocumentOrEmailAsync(document, email);
    }

    private static RequestRegisterUserDTO CreateBidderRequest(
        string? name = null,
        string? email = null,
        DateOnly? birthDate = null,
        string? document = null,
        string? password = null)
    {
        return new RequestRegisterUserDTO(
            name ?? "Integration Bidder",
            email ?? $"bidder-{Guid.NewGuid():N}@integration.test",
            "Integration test biography",
            birthDate ?? new DateOnly(2000, 1, 1),
            document ?? GenerateCpf(),
            password ?? "Integration@123"
        );
    }

    private static RequestRegisterUserDTO CreateSellerRequest(
        string? name = null,
        string? email = null,
        DateOnly? birthDate = null,
        string? document = null,
        string? password = null)
    {
        return new RequestRegisterUserDTO(
            name ?? "Integration Seller",
            email ?? $"seller-{Guid.NewGuid():N}@integration.test",
            "Integration test biography",
            birthDate ?? new DateOnly(2000, 1, 1),
            document ?? GenerateCnpj(),
            password ?? "Integration@123"
        );
    }

    private static string GenerateCpf()
    {
        var numbers = Enumerable.Range(0, 9)
            .Select(_ => Random.Shared.Next(0, 10))
            .ToArray();

        var firstDigit = CalculateDigit(numbers, 10);
        var secondDigit = CalculateDigit(
            [.. numbers, firstDigit],
            11
        );

        return string.Concat(numbers) + firstDigit + secondDigit;
    }

    private static int CalculateDigit(int[] numbers, int initialWeight)
    {
        var sum = numbers
            .Select((number, index) => number * (initialWeight - index))
            .Sum();

        var remainder = sum % 11;

        return remainder < 2 ? 0 : 11 - remainder;
    }

    private static string GenerateCnpj()
    {
        var numbers = Enumerable.Range(0, 8)
            .Select(_ => Random.Shared.Next(0, 10))
            .Concat([0, 0, 0, 1])
            .ToArray();

        var firstDigit = CalculateCnpjDigit(
            numbers,
            [5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2]
        );

        var secondDigit = CalculateCnpjDigit(
            [.. numbers, firstDigit],
            [6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2]
        );

        return string.Concat(numbers) + firstDigit + secondDigit;
    }

    private static int CalculateCnpjDigit(int[] numbers, int[] weights)
    {
        var sum = numbers
            .Select((number, index) => number * weights[index])
            .Sum();

        var remainder = sum % 11;

        return remainder < 2 ? 0 : 11 - remainder;
    }

    private async Task<UsersProfile> CreateUserProfileAsync(string password = "Integration@123")
    {
        using var scope = _factory.Services.CreateScope();

        var context = scope.ServiceProvider.GetRequiredService<UserContext>();

        var passwordHashService = scope.ServiceProvider
            .GetRequiredService<IPasswordHashService>();

        var name = $"Integration User {Guid.NewGuid():N}";
        var email = $"user-{Guid.NewGuid():N}@integration.test";

        var document = Random.Shared
            .NextInt64(1_000_000_000_000, 9_999_999_999_999)
            .ToString();

        var request = new RequestRegisterUserDTO(
            Name: name,
            Email: email,
            Bio: "Integration test biography",
            BirthDate: new DateOnly(2000, 1, 1),
            Document: document,
            Password: password
        );

        request.SetHashedPassword(
            passwordHashService.GenerateHash(request.Password)
        );

        var profile = new UsersProfile(request, ERole.BIDDER);

        profile.User.Activate();

        await context.UsersProfile.AddAsync(profile);
        await context.SaveChangesAsync();

        return profile;
    }

    #endregion
}
