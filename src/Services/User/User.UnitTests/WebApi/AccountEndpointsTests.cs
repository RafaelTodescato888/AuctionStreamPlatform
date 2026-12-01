
using CrossCutting.Errors.Base;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using System.Net;
using System.Net.Http.Json;
using User.Domain.Dto.Account.Request;
using User.Domain.Enums;
using User.Domain.Errors.Account.Activation;
using User.Domain.Errors.Account.Review;
using User.Domain.Errors.Common;
using User.Domain.Errors.Common.Authentication;
using User.Domain.Interfaces.UseCase.Account.Commands;
using User.WebApi.Endpoints;

namespace User.UnitTests.WebApi;

public sealed class AccountEndpointsTests
{
    private readonly Mock<IActivateBidderAccountUseCase> _activateUseCaseMock = new();
    private readonly Mock<IReviewSellerApplicationUseCase> _reviewUseCaseMock = new();

    private async Task<WebApplication> CreateAppAsync()
    {
        var builder = WebApplication.CreateBuilder();

        builder.WebHost.UseTestServer();

        builder.Services.AddSingleton<IActivateBidderAccountUseCase>(
            _activateUseCaseMock.Object);

        builder.Services.AddSingleton<IReviewSellerApplicationUseCase>(
            _reviewUseCaseMock.Object);

        var app = builder.Build();

        app.MapAccountEndpoints();

        await app.StartAsync();

        return app;
    }

    private static RequestSellerVerificationDTO CreateSellerReviewRequest(
        ESellerApplicationStatus status = ESellerApplicationStatus.APPROVED)
    {
        return new RequestSellerVerificationDTO
        {
            Id = Guid.NewGuid(),
            Status = status,
            Comments = "Application reviewed."
        };
    }

    #region [Activate Bidder]

    [Fact]
    public async Task ActivateBidder_Should_ReturnOk_When_ActivationSucceeds()
    {
        const string code = "123456";

        _activateUseCaseMock
            .Setup(x => x.ActivateAsync(code, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        await using var app = await CreateAppAsync();
        using var client = app.GetTestClient();

        var response = await client.PatchAsync(
            $"/account/bidder/activate?code={code}",
            null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var content = await response.Content.ReadFromJsonAsync<bool>();

        Assert.True(content);

        _activateUseCaseMock.Verify(
            x => x.ActivateAsync(code, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ActivateBidder_Should_ReturnBadRequest_When_CodeIsInvalid()
    {
        const string code = "123456";

        _activateUseCaseMock
            .Setup(x => x.ActivateAsync(code, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CodeIsInvalidError());

        await using var app = await CreateAppAsync();
        using var client = app.GetTestClient();

        var response = await client.PatchAsync(
            $"/account/bidder/activate?code={code}",
            null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        _activateUseCaseMock.Verify(
            x => x.ActivateAsync(code, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ActivateBidder_Should_ReturnForbidden_When_UserIsNotAuthorized()
    {
        const string code = "123456";

        _activateUseCaseMock
            .Setup(x => x.ActivateAsync(code, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserIsNotAuthorizedError());

        await using var app = await CreateAppAsync();
        using var client = app.GetTestClient();

        var response = await client.PatchAsync(
            $"/account/bidder/activate?code={code}",
            null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ActivateBidder_Should_ReturnNotFound_When_UserDoesNotExist()
    {
        const string code = "123456";

        _activateUseCaseMock
            .Setup(x => x.ActivateAsync(code, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserNotFoundError());

        await using var app = await CreateAppAsync();
        using var client = app.GetTestClient();

        var response = await client.PatchAsync(
            $"/account/bidder/activate?code={code}",
            null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ActivateBidder_Should_ReturnLocked_When_MaximumAttemptsHaveBeenReached()
    {
        const string code = "123456";

        _activateUseCaseMock
            .Setup(x => x.ActivateAsync(code, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AccountActivationMaxAttemptsReached());

        await using var app = await CreateAppAsync();
        using var client = app.GetTestClient();

        var response = await client.PatchAsync(
            $"/account/bidder/activate?code={code}",
            null);

        Assert.Equal((HttpStatusCode)423, response.StatusCode);
    }

    [Fact]
    public async Task ActivateBidder_Should_ReturnInternalServerError_When_DatabaseErrorOccurs()
    {
        const string code = "123456";

        _activateUseCaseMock
            .Setup(x => x.ActivateAsync(code, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DatabaseError());

        await using var app = await CreateAppAsync();
        using var client = app.GetTestClient();

        var response = await client.PatchAsync(
            $"/account/bidder/activate?code={code}",
            null);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
    }

    [Fact]
    public async Task ActivateBidder_Should_ReturnBadRequest_When_CodeIsMissing()
    {
        await using var app = await CreateAppAsync();
        using var client = app.GetTestClient();

        var response = await client.PatchAsync(
            "/account/bidder/activate",
            null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        _activateUseCaseMock.Verify(
            x => x.ActivateAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ActivateBidder_Should_PropagateCodeToUseCase()
    {
        const string code = "987654";

        _activateUseCaseMock
            .Setup(x => x.ActivateAsync(code, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        await using var app = await CreateAppAsync();
        using var client = app.GetTestClient();

        await client.PatchAsync(
            $"/account/bidder/activate?code={code}",
            null);

        _activateUseCaseMock.Verify(
            x => x.ActivateAsync(code, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    #endregion

    #region [Review Seller]

    [Fact]
    public async Task ReviewSeller_Should_ReturnOk_When_ReviewSucceeds()
    {
        var request = CreateSellerReviewRequest();

        _reviewUseCaseMock
            .Setup(x => x.ExecuteAsync(
                It.IsAny<RequestSellerVerificationDTO>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        await using var app = await CreateAppAsync();
        using var client = app.GetTestClient();

        var response = await client.PatchAsJsonAsync(
            "/account/seller/review",
            request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var content = await response.Content.ReadFromJsonAsync<bool>();

        Assert.True(content);

        _reviewUseCaseMock.Verify(
            x => x.ExecuteAsync(
                It.Is<RequestSellerVerificationDTO>(dto =>
                    dto.Id == request.Id &&
                    dto.Status == request.Status &&
                    dto.Comments == request.Comments),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ReviewSeller_Should_ReturnBadRequest_When_StatusIsNotAllowed()
    {
        var request = CreateSellerReviewRequest();

        var error = new SellerApplicationStatusNotAllowedError();

        _reviewUseCaseMock
            .Setup(x => x.ExecuteAsync(
                It.IsAny<RequestSellerVerificationDTO>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(error);

        await using var app = await CreateAppAsync();
        using var client = app.GetTestClient();

        var response = await client.PatchAsJsonAsync(
            "/account/seller/review",
            request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ReviewSeller_Should_ReturnForbidden_When_UserIsNotAuthorized()
    {
        var request = CreateSellerReviewRequest();

        _reviewUseCaseMock
            .Setup(x => x.ExecuteAsync(
                It.IsAny<RequestSellerVerificationDTO>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserIsNotAuthorizedError());

        await using var app = await CreateAppAsync();
        using var client = app.GetTestClient();

        var response = await client.PatchAsJsonAsync(
            "/account/seller/review",
            request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ReviewSeller_Should_ReturnNotFound_When_ReviewerOrApplicationDoesNotExist()
    {
        var request = CreateSellerReviewRequest();

        _reviewUseCaseMock
            .Setup(x => x.ExecuteAsync(
                It.IsAny<RequestSellerVerificationDTO>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SellerApplicationNotFoundError());

        await using var app = await CreateAppAsync();
        using var client = app.GetTestClient();

        var response = await client.PatchAsJsonAsync(
            "/account/seller/review",
            request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ReviewSeller_Should_ReturnExpectedStatus_When_ApplicationWasAlreadyReviewed()
    {
        var request = CreateSellerReviewRequest();

        var error = new SellerApplicationAlreadyReviewedError();

        _reviewUseCaseMock
            .Setup(x => x.ExecuteAsync(
                It.IsAny<RequestSellerVerificationDTO>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(error);

        await using var app = await CreateAppAsync();
        using var client = app.GetTestClient();

        var response = await client.PatchAsJsonAsync(
            "/account/seller/review",
            request);

        Assert.Equal((HttpStatusCode)error.HttpErrorCode, response.StatusCode);
    }

    [Fact]
    public async Task ReviewSeller_Should_ReturnInternalServerError_When_DatabaseErrorOccurs()
    {
        var request = CreateSellerReviewRequest();

        _reviewUseCaseMock
            .Setup(x => x.ExecuteAsync(
                It.IsAny<RequestSellerVerificationDTO>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DatabaseError());

        await using var app = await CreateAppAsync();
        using var client = app.GetTestClient();

        var response = await client.PatchAsJsonAsync(
            "/account/seller/review",
            request);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
    }

    [Fact]
    public async Task ReviewSeller_Should_ReturnBadRequest_When_BodyIsMissing()
    {
        await using var app = await CreateAppAsync();
        using var client = app.GetTestClient();

        var response = await client.PatchAsync(
            "/account/seller/review",
            null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        _reviewUseCaseMock.Verify(
            x => x.ExecuteAsync(
                It.IsAny<RequestSellerVerificationDTO>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ReviewSeller_Should_PropagateRequestToUseCase()
    {
        var request = CreateSellerReviewRequest(
            ESellerApplicationStatus.REJECTED);

        _reviewUseCaseMock
            .Setup(x => x.ExecuteAsync(
                It.IsAny<RequestSellerVerificationDTO>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        await using var app = await CreateAppAsync();
        using var client = app.GetTestClient();

        await client.PatchAsJsonAsync(
            "/account/seller/review",
            request);

        _reviewUseCaseMock.Verify(
            x => x.ExecuteAsync(
                It.Is<RequestSellerVerificationDTO>(dto =>
                    dto.Id == request.Id &&
                    dto.Status == ESellerApplicationStatus.REJECTED &&
                    dto.Comments == request.Comments),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    #endregion
}
