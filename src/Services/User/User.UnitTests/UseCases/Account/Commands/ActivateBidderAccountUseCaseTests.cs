using CrossCutting.Errors.Base;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using System.Security.Claims;
using User.Domain.Constants.Configuration;
using User.Domain.Dto.Account.Response;
using User.Domain.Errors.Account.Activation;
using User.Domain.Errors.Common;
using User.Domain.Errors.Common.Authentication;
using User.Domain.Interfaces.Repositories.User;
using User.Domain.Interfaces.Repositories.UserVerification;
using User.Domain.Interfaces.UoW;
using User.Application.UseCases.Account.Commands;
using User.Domain.Dto.Account.Request;
using User.Domain.Interfaces.Services.Metrics;

namespace User.UnitTests.UseCases.Account.Commands;

public sealed class ActivateBidderAccountUseCaseTests
{
    private readonly Mock<IHttpContextAccessor> _httpContextAccessorMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
    private readonly Mock<IUsersVerificationRepository> _verificationRepositoryMock = new();
    private readonly Mock<IUsersRepository> _userRepositoryMock = new();
    private readonly Mock<IDbContextTransaction> _transactionMock = new();
    private readonly Mock<IMetricsService> _metricsServiceMock = new();

    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _verificationId = Guid.NewGuid();

    private const string ValidCode = "123456";
    private const sbyte MaxAttempts = 5;

    private readonly ActivateBidderAccountUseCase _sut;

    public ActivateBidderAccountUseCaseTests()
    {
        var options = Options.Create(new UserVerificationsConfig
        {
            MaxEmailConfirmationAttempts = MaxAttempts
        });

        _unitOfWorkMock
            .SetupGet(x => x.UsersVerificationRepository)
            .Returns(_verificationRepositoryMock.Object);

        _unitOfWorkMock
            .SetupGet(x => x.UserRepository)
            .Returns(_userRepositoryMock.Object);

        _unitOfWorkMock
            .Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(_transactionMock.Object);

        _transactionMock
            .Setup(x => x.CommitAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _sut = new ActivateBidderAccountUseCase(
            _metricsServiceMock.Object,
            _httpContextAccessorMock.Object,
            NullLogger<ActivateBidderAccountUseCase>.Instance,
            _unitOfWorkMock.Object,
            options);
    }

    [Fact]
    public async Task ActivateAsync_Should_ReturnUserIsNotAuthorizedError_When_HttpContextIsNull()
    {
        // Arrange
        _httpContextAccessorMock.SetupGet(x => x.HttpContext).Returns((HttpContext?)null);

        // Act
        var result = await _sut.ActivateAsync(ValidCode);

        // Assert
        Assert.True(result.IsT1);
        Assert.IsType<UserIsNotAuthorizedError>(result.AsT1);

        _verificationRepositoryMock.Verify(
            x => x.GetAsync(It.IsAny<RequestUserVerificationDTO>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ActivateAsync_Should_ReturnUserIsNotAuthorizedError_When_UserIsNotAuthenticated()
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.User = new ClaimsPrincipal(new ClaimsIdentity());

        _httpContextAccessorMock.SetupGet(x => x.HttpContext).Returns(context);

        // Act
        var result = await _sut.ActivateAsync(ValidCode);

        // Assert
        Assert.True(result.IsT1);
        Assert.IsType<UserIsNotAuthorizedError>(result.AsT1);
    }

    [Fact]
    public async Task ActivateAsync_Should_ReturnUserIsNotAuthorizedError_When_UserIdClaimIsInvalid()
    {
        // Arrange
        var context = CreateAuthenticatedContext("invalid-guid");

        _httpContextAccessorMock.SetupGet(x => x.HttpContext).Returns(context);

        // Act
        var result = await _sut.ActivateAsync(ValidCode);

        // Assert
        Assert.True(result.IsT1);
        Assert.IsType<UserIsNotAuthorizedError>(result.AsT1);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("   ")]
    public async Task ActivateAsync_Should_ReturnCodeCanNotBeEmpty_When_CodeIsEmpty(string code)
    {
        // Arrange
        SetupAuthenticatedContext();

        // Act
        var result = await _sut.ActivateAsync(code);

        // Assert
        Assert.True(result.IsT1);
        Assert.IsType<CodeCanNotBeEmpty>(result.AsT1);

        _verificationRepositoryMock.Verify(
            x => x.GetAsync(It.IsAny<RequestUserVerificationDTO>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ActivateAsync_Should_ReturnUserNotFoundError_When_VerificationDoesNotExist()
    {
        // Arrange
        SetupAuthenticatedContext();

        _verificationRepositoryMock
            .Setup(x => x.GetAsync(
                It.IsAny<RequestUserVerificationDTO>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((ResponseUserVerificationDTO?)null);

        // Act
        var result = await _sut.ActivateAsync(ValidCode);

        // Assert
        Assert.True(result.IsT1);
        Assert.IsType<UserNotFoundError>(result.AsT1);

        _transactionMock.Verify(
            x => x.CommitAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ActivateAsync_Should_ReturnCodeExpiredError_When_VerificationHasExpired()
    {
        // Arrange
        SetupAuthenticatedContext();

        SetupVerification(
            code: ValidCode,
            expiresAt: DateTime.UtcNow.AddMinutes(-1));

        // Act
        var result = await _sut.ActivateAsync(ValidCode);

        // Assert
        Assert.True(result.IsT1);
        Assert.IsType<CodeExpiredError>(result.AsT1);

        _verificationRepositoryMock.Verify(
            x => x.IncrementAttemptsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);

        _transactionMock.Verify(
            x => x.CommitAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ActivateAsync_Should_ReturnCodeIsInvalidError_When_CodeDoesNotMatch()
    {
        // Arrange
        SetupAuthenticatedContext();

        SetupVerification(code: "654321", attempts: 0);

        _verificationRepositoryMock
            .Setup(x => x.IncrementAttemptsAsync(_verificationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await _sut.ActivateAsync(ValidCode);

        // Assert
        Assert.True(result.IsT1);
        Assert.IsType<CodeIsInvalidError>(result.AsT1);

        _verificationRepositoryMock.Verify(
            x => x.IncrementAttemptsAsync(_verificationId, It.IsAny<CancellationToken>()),
            Times.Once);

        _transactionMock.Verify(
            x => x.CommitAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ActivateAsync_Should_ReturnDatabaseError_When_IncrementAttemptsFails()
    {
        // Arrange
        SetupAuthenticatedContext();

        SetupVerification(code: "654321", attempts: 0);

        _verificationRepositoryMock
            .Setup(x => x.IncrementAttemptsAsync(_verificationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        var result = await _sut.ActivateAsync(ValidCode);

        // Assert
        Assert.True(result.IsT1);
        Assert.IsType<DatabaseError>(result.AsT1);

        _transactionMock.Verify(
            x => x.CommitAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ActivateAsync_Should_ReturnMaxAttemptsError_When_MaximumAttemptsHaveBeenReached()
    {
        // Arrange
        SetupAuthenticatedContext();

        SetupVerification(
            code: "654321",
            attempts: MaxAttempts - 1);

        // Act
        var result = await _sut.ActivateAsync(ValidCode);

        // Assert
        Assert.True(result.IsT1);
        Assert.IsType<AccountActivationMaxAttemptsReached>(result.AsT1);

        _verificationRepositoryMock.Verify(
            x => x.IncrementAttemptsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);

        _transactionMock.Verify(
            x => x.CommitAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ActivateAsync_Should_ReturnDatabaseError_When_MarkingVerificationAsUsedFails()
    {
        // Arrange
        SetupAuthenticatedContext();
        SetupVerification(code: ValidCode);

        _verificationRepositoryMock
            .Setup(x => x.MarkAsUsedAsync(_verificationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        var result = await _sut.ActivateAsync(ValidCode);

        // Assert
        Assert.True(result.IsT1);
        Assert.IsType<DatabaseError>(result.AsT1);

        _userRepositoryMock.Verify(
            x => x.ActivateUserAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);

        _transactionMock.Verify(
            x => x.CommitAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ActivateAsync_Should_ReturnDatabaseError_When_ActivatingUserFails()
    {
        // Arrange
        SetupAuthenticatedContext();
        SetupVerification(code: ValidCode);

        _verificationRepositoryMock
            .Setup(x => x.MarkAsUsedAsync(_verificationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _userRepositoryMock
            .Setup(x => x.ActivateUserAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        var result = await _sut.ActivateAsync(ValidCode);

        // Assert
        Assert.True(result.IsT1);
        Assert.IsType<DatabaseError>(result.AsT1);

        _transactionMock.Verify(
            x => x.CommitAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ActivateAsync_Should_ReturnTrue_When_ActivationSucceeds()
    {
        // Arrange
        SetupAuthenticatedContext();
        SetupVerification(code: ValidCode);

        _verificationRepositoryMock
            .Setup(x => x.MarkAsUsedAsync(_verificationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _userRepositoryMock
            .Setup(x => x.ActivateUserAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await _sut.ActivateAsync(ValidCode);

        // Assert
        Assert.True(result.IsT0);
        Assert.True(result.AsT0);

        _verificationRepositoryMock.Verify(
            x => x.MarkAsUsedAsync(_verificationId, It.IsAny<CancellationToken>()),
            Times.Once);

        _userRepositoryMock.Verify(
            x => x.ActivateUserAsync(_userId, It.IsAny<CancellationToken>()),
            Times.Once);

        _transactionMock.Verify(
            x => x.CommitAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ActivateAsync_Should_PropagateCancellationToken_When_ActivatingAccount()
    {
        // Arrange
        SetupAuthenticatedContext();
        SetupVerification(code: ValidCode);

        using var cancellationTokenSource = new CancellationTokenSource();
        var cancellationToken = cancellationTokenSource.Token;

        _verificationRepositoryMock
            .Setup(x => x.MarkAsUsedAsync(_verificationId, cancellationToken))
            .ReturnsAsync(true);

        _userRepositoryMock
            .Setup(x => x.ActivateUserAsync(_userId, cancellationToken))
            .ReturnsAsync(true);

        // Act
        var result = await _sut.ActivateAsync(ValidCode, cancellationToken);

        // Assert
        Assert.True(result.IsT0);

        _verificationRepositoryMock.Verify(
            x => x.GetAsync(
                It.IsAny<RequestUserVerificationDTO>(),
                cancellationToken),
            Times.Once);

        _verificationRepositoryMock.Verify(
            x => x.MarkAsUsedAsync(_verificationId, cancellationToken),
            Times.Once);

        _userRepositoryMock.Verify(
            x => x.ActivateUserAsync(_userId, cancellationToken),
            Times.Once);

        _transactionMock.Verify(
            x => x.CommitAsync(cancellationToken),
            Times.Once);
    }

    private void SetupAuthenticatedContext()
    {
        var context = CreateAuthenticatedContext(_userId.ToString());
        _httpContextAccessorMock.SetupGet(x => x.HttpContext).Returns(context);
    }

    private static DefaultHttpContext CreateAuthenticatedContext(string userId)
    {
        var context = new DefaultHttpContext();

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId)
        };

        context.User = new ClaimsPrincipal(
            new ClaimsIdentity(claims, "TestAuthentication"));

        return context;
    }

    private void SetupVerification(
        string code,
        short attempts = 0,
        DateTime? expiresAt = null)
    {
        var verification = new ResponseUserVerificationDTO(
            _verificationId,
            _userId,
            code,
            attempts,
            expiresAt ?? DateTime.UtcNow.AddMinutes(5));

        _verificationRepositoryMock
            .Setup(x => x.GetAsync(
                It.IsAny<RequestUserVerificationDTO>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(verification);
    }
}