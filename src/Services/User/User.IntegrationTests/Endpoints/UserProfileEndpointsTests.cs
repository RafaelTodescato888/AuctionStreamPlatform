using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using User.Domain.Dto.Register.Request;
using User.Domain.Dto.Update.Request;
using User.Domain.Entities;
using User.Domain.Enums;
using User.Domain.Interfaces.Services.Authentication.Register;
using User.Infrastructure.Context;
using User.IntegrationTests.Fixtures;

namespace User.IntegrationTests.Endpoints;

public sealed class UserProfileEndpointsTests : IClassFixture<DatabaseFixture>, IAsyncLifetime
{
    private readonly DatabaseFixture _databaseFixture;

    private UserApiFactory _factory = null!;
    private HttpClient _client = null!;

    public UserProfileEndpointsTests(DatabaseFixture databaseFixture)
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

    #region GET /profile

    [Fact]
    public async Task Get_Should_ReturnForbidden_When_UserIsNotAuthenticated()
    {
        // Arrange

        // Act
        var response = await _client.GetAsync("/profile");

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Get_Should_ReturnOk_When_UserExists()
    {
        // Arrange
        var profile = await CreateUserProfileAsync();

        AuthenticateAs(profile.User.Id);

        // Act
        var response = await _client.GetAsync("/profile");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var content = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(profile.Name, content.GetProperty("name").GetString());
        Assert.Equal(profile.Email, content.GetProperty("email").GetString());
        Assert.Equal(profile.Bio, content.GetProperty("bio").GetString());
    }

    [Fact]
    public async Task Get_Should_ReturnNotFound_When_UserDoesNotExist()
    {
        // Arrange
        AuthenticateAs(Guid.NewGuid());

        // Act
        var response = await _client.GetAsync("/profile");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    #endregion

    #region PATCH /profile

    [Fact]
    public async Task Patch_Should_ReturnOk_When_RequestIsValid()
    {
        // Arrange
        var profile = await CreateUserProfileAsync();

        AuthenticateAs(profile.User.Id);

        var request = new RequestUpdateProfileUserDTO(
            Name: "Updated User",
            Bio: "Updated biography"
        );

        // Act
        var response = await _client.PatchAsJsonAsync("/profile", request);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<bool>();

        Assert.True(result);

        // Verifica a persistência consultando novamente pela API.
        var getResponse = await _client.GetAsync("/profile");

        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        var updatedProfile = await getResponse.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(
            request.Name,
            updatedProfile.GetProperty("name").GetString()
        );

        Assert.Equal(
            request.Bio,
            updatedProfile.GetProperty("bio").GetString()
        );
    }

    [Fact]
    public async Task Patch_Should_ReturnBadRequest_When_NameIsEmpty()
    {
        // Arrange
        var profile = await CreateUserProfileAsync();

        AuthenticateAs(profile.User.Id);

        var request = new RequestUpdateProfileUserDTO(
            Name: string.Empty,
            Bio: "Valid biography"
        );

        // Act
        var response = await _client.PatchAsJsonAsync("/profile", request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Patch_Should_ReturnBadRequest_When_NameExceedsMaximumLength()
    {
        // Arrange
        var profile = await CreateUserProfileAsync();

        AuthenticateAs(profile.User.Id);

        var request = new RequestUpdateProfileUserDTO(
            Name: new string('N', 51),
            Bio: "Valid biography"
        );

        // Act
        var response = await _client.PatchAsJsonAsync("/profile", request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Patch_Should_ReturnBadRequest_When_BioExceedsMaximumLength()
    {
        // Arrange
        var profile = await CreateUserProfileAsync();

        AuthenticateAs(profile.User.Id);

        var request = new RequestUpdateProfileUserDTO(
            Name: "Valid Name",
            Bio: new string('B', 151)
        );

        // Act
        var response = await _client.PatchAsJsonAsync("/profile", request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Patch_Should_ReturnNotFound_When_UserDoesNotExist()
    {
        // Arrange
        AuthenticateAs(Guid.NewGuid());

        var request = new RequestUpdateProfileUserDTO(
            Name: "Updated User",
            Bio: "Updated biography"
        );

        // Act
        var response = await _client.PatchAsJsonAsync("/profile", request);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    #endregion

    #region Helpers

    private void AuthenticateAs(Guid userId)
    {
        _client.DefaultRequestHeaders.Remove("X-Test-UserId");

        _client.DefaultRequestHeaders.Add(
            "X-Test-UserId",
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
