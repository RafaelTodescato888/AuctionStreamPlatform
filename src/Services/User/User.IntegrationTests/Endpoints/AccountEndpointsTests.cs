
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using User.Domain.Dto.Account.Request;
using User.Domain.Dto.Register.Request;
using User.Domain.Entities;
using User.Domain.Enums;
using User.Domain.Interfaces.Services.Authentication.Register;
using User.Domain.Interfaces.UoW;
using User.Infrastructure.Context;
using User.IntegrationTests.Authentication;
using User.IntegrationTests.Fixtures;

namespace User.IntegrationTests.Endpoints;

public sealed class AccountEndpointsTests : IClassFixture<DatabaseFixture>, IAsyncLifetime
{
    private readonly DatabaseFixture _databaseFixture;

    private UserApiFactory _factory = null!;
    private HttpClient _client = null!;

    public AccountEndpointsTests(DatabaseFixture databaseFixture)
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

    #region PATCH /account/bidder/activate

    [Fact]
    public async Task ActivateBidder_Should_ReturnForbidden_When_UserIsNotAuthenticated()
    {
        // Arrange

        // Act
        var response = await _client.PatchAsync(
            "/account/bidder/activate?code=123456",
            null
        );

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ActivateBidder_Should_ReturnBadRequest_When_CodeIsEmpty()
    {
        // Arrange
        var profile = await CreateUserProfileAsync();
        AuthenticateAs(profile.User.Id);

        // Act
        var response = await _client.PatchAsync(
            "/account/bidder/activate?code=",
            null
        );

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ActivateBidder_Should_ReturnNotFound_When_VerificationDoesNotExist()
    {
        // Arrange
        var profile = await CreateUserProfileAsync();
        AuthenticateAs(profile.User.Id);

        // Act
        var response = await _client.PatchAsync(
            "/account/bidder/activate?code=123456",
            null
        );

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    #endregion

    #region PATCH /account/seller/review

    [Fact]
    public async Task ReviewSeller_Should_ReturnForbidden_When_UserIsNotAuthenticated()
    {
        // Arrange
        var request = new RequestSellerVerificationDTO
        {
            Id = Guid.NewGuid(),
            Status = ESellerApplicationStatus.APPROVED,
            Comments = "Approved"
        };

        // Act
        var response = await _client.PatchAsJsonAsync(
            "/account/seller/review",
            request
        );

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ReviewSeller_Should_ReturnBadRequest_When_StatusIsNotAllowed()
    {
        // Arrange
        var profile = await CreateUserProfileAsync();
        AuthenticateAs(profile.User.Id);

        var request = new RequestSellerVerificationDTO
        {
            Id = Guid.NewGuid(),
            Status = (ESellerApplicationStatus)999,
            Comments = "Invalid status"
        };

        // Act
        var response = await _client.PatchAsJsonAsync(
            "/account/seller/review",
            request
        );

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ReviewSeller_Should_ReturnNotFound_When_ReviewerDoesNotExist()
    {
        // Arrange
        AuthenticateAs(Guid.NewGuid());

        var request = new RequestSellerVerificationDTO
        {
            Id = Guid.NewGuid(),
            Status = ESellerApplicationStatus.APPROVED,
            Comments = "Approved"
        };

        // Act
        var response = await _client.PatchAsJsonAsync(
            "/account/seller/review",
            request
        );

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ReviewSeller_Should_ReturnNotFound_When_ApplicationDoesNotExist()
    {
        // Arrange
        var profile = await CreateUserProfileAsync();
        AuthenticateAs(profile.User.Id);

        var request = new RequestSellerVerificationDTO
        {
            Id = Guid.NewGuid(),
            Status = ESellerApplicationStatus.APPROVED,
            Comments = "Approved"
        };

        // Act
        var response = await _client.PatchAsJsonAsync(
            "/account/seller/review",
            request
        );

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ReviewSeller_Should_ReturnOk_When_ApplicationIsApproved()
    {
        // Arrange
        var profile = await CreateUserProfileAsync();
        AuthenticateAs(profile.User.Id);

        Guid applicationId;

        using (var scope = _factory.Services.CreateScope())
        {
            var unitOfWork = scope.ServiceProvider
                .GetRequiredService<IUnitOfWork>();

            var createdApplication = await unitOfWork
                .SellersApplicationRepository
                .CreateAsync(profile.User.Id);

            Assert.NotNull(createdApplication);

            applicationId = createdApplication.Value;
        }

        var request = new RequestSellerVerificationDTO
        {
            Id = applicationId,
            Status = ESellerApplicationStatus.APPROVED,
            Comments = "Application approved"
        };

        // Act
        var response = await _client.PatchAsJsonAsync(
            "/account/seller/review",
            request
        );

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<bool>();

        Assert.True(result);
    }

    #endregion

    #region Helpers

    private void AuthenticateAs(Guid userId)
    {
        _client.DefaultRequestHeaders.Remove(
            TestAuthenticationHandler.UserIdHeader
        );

        _client.DefaultRequestHeaders.Add(
            TestAuthenticationHandler.UserIdHeader,
            userId.ToString()
        );
    }

    private async Task<UsersProfile> CreateUserProfileAsync()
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
            Password: "Integration@123"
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
