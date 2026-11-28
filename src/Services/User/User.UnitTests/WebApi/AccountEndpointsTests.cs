using CrossCutting.Errors.Base;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using System.Net;
using System.Net.Http.Json;
using User.Domain.Errors.Account.Activation;
using User.Domain.Errors.Common;
using User.Domain.Errors.Common.Authentication;
using User.Domain.Interfaces.UseCase.Account.Commands;
using User.WebApi.Endpoints;

namespace User.UnitTests.WebApi;

public sealed class AccountEndpointsTests
{
    private readonly Mock<IActivateBidderAccountUseCase> _useCaseMock = new();

    private async Task<WebApplication> CreateAppAsync()
    {
        var builder = WebApplication.CreateBuilder();

        builder.WebHost.UseTestServer();

        builder.Services.AddSingleton<IActivateBidderAccountUseCase>(
            _useCaseMock.Object);

        var app = builder.Build();

        app.MapAccountEndpoints();

        await app.StartAsync();

        return app;
    }

    [Fact]
    public async Task ActivateBidder_Should_ReturnOk_When_ActivationSucceeds()
    {
        // Arrange
        const string code = "123456";

        _useCaseMock
            .Setup(x => x.ActivateAsync(code, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        await using var app = await CreateAppAsync();
        using var client = app.GetTestClient();

        // Act
        var response = await client.PatchAsync(
            $"/account/bidder/activate?code={code}",
            null);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var content = await response.Content.ReadFromJsonAsync<bool>();

        Assert.True(content);

        _useCaseMock.Verify(
            x => x.ActivateAsync(code, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ActivateBidder_Should_ReturnBadRequest_When_CodeIsInvalid()
    {
        // Arrange
        const string code = "123456";

        _useCaseMock
            .Setup(x => x.ActivateAsync(code, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CodeIsInvalidError());

        await using var app = await CreateAppAsync();
        using var client = app.GetTestClient();

        // Act
        var response = await client.PatchAsync(
            $"/account/bidder/activate?code={code}",
            null);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        _useCaseMock.Verify(
            x => x.ActivateAsync(code, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ActivateBidder_Should_ReturnForbidden_When_UserIsNotAuthorized()
    {
        // Arrange
        const string code = "123456";

        _useCaseMock
            .Setup(x => x.ActivateAsync(code, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserIsNotAuthorizedError());

        await using var app = await CreateAppAsync();
        using var client = app.GetTestClient();

        // Act
        var response = await client.PatchAsync(
            $"/account/bidder/activate?code={code}",
            null);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ActivateBidder_Should_ReturnNotFound_When_UserDoesNotExist()
    {
        // Arrange
        const string code = "123456";

        _useCaseMock
            .Setup(x => x.ActivateAsync(code, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserNotFoundError());

        await using var app = await CreateAppAsync();
        using var client = app.GetTestClient();

        // Act
        var response = await client.PatchAsync(
            $"/account/bidder/activate?code={code}",
            null);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ActivateBidder_Should_ReturnLocked_When_MaximumAttemptsHaveBeenReached()
    {
        // Arrange
        const string code = "123456";

        _useCaseMock
            .Setup(x => x.ActivateAsync(code, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AccountActivationMaxAttemptsReached());

        await using var app = await CreateAppAsync();
        using var client = app.GetTestClient();

        // Act
        var response = await client.PatchAsync(
            $"/account/bidder/activate?code={code}",
            null);

        // Assert
        Assert.Equal((HttpStatusCode)423, response.StatusCode);
    }

    [Fact]
    public async Task ActivateBidder_Should_ReturnInternalServerError_When_DatabaseErrorOccurs()
    {
        // Arrange
        const string code = "123456";

        _useCaseMock
            .Setup(x => x.ActivateAsync(code, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DatabaseError());

        await using var app = await CreateAppAsync();
        using var client = app.GetTestClient();

        // Act
        var response = await client.PatchAsync(
            $"/account/bidder/activate?code={code}",
            null);

        // Assert
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
    }

    [Fact]
    public async Task ActivateBidder_Should_ReturnBadRequest_When_CodeIsMissing()
    {
        // Arrange
        await using var app = await CreateAppAsync();
        using var client = app.GetTestClient();

        // Act
        var response = await client.PatchAsync(
            "/account/bidder/activate",
            null);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        _useCaseMock.Verify(
            x => x.ActivateAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ActivateBidder_Should_PropagateCodeToUseCase()
    {
        // Arrange
        const string code = "987654";

        _useCaseMock
            .Setup(x => x.ActivateAsync(code, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        await using var app = await CreateAppAsync();
        using var client = app.GetTestClient();

        // Act
        await client.PatchAsync(
            $"/account/bidder/activate?code={code}",
            null);

        // Assert
        _useCaseMock.Verify(
            x => x.ActivateAsync(code, It.IsAny<CancellationToken>()),
            Times.Once);
    }
}