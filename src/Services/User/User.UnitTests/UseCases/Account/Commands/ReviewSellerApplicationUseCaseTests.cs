
using CrossCutting.Errors.Base;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using System.Security.Claims;
using User.Application.UseCases.Account.Commands;
using User.Domain.Constants.BusinessDomain;
using User.Domain.Dto.Account.Request;
using User.Domain.Enums;
using User.Domain.Errors.Account.Review;
using User.Domain.Errors.Common;
using User.Domain.Errors.Common.Authentication;
using User.Domain.Interfaces.Repositories.SellerApplication;
using User.Domain.Interfaces.Repositories.User;
using User.Domain.Interfaces.Services.Metrics;
using User.Domain.Interfaces.UoW;

namespace User.UnitTests.UseCases.Account.Commands;

public class ReviewSellerApplicationUseCaseTests
{
    private readonly Mock<IUnitOfWork> _unitOfWork;
    private readonly Mock<IUsersRepository> _usersRepository;
    private readonly Mock<ISellersApplicationRepository> _sellersApplicationRepository;
    private readonly Mock<IDbContextTransaction> _transaction;
    private readonly Mock<IMetricsService> _metricsService;
    private readonly IHttpContextAccessor _httpContextAccessor;

    private readonly ReviewSellerApplicationUseCase _sut;

    private readonly Guid _reviewerId = Guid.NewGuid();
    private readonly Guid _applicationId = Guid.NewGuid();
    private readonly Guid _sellerId = Guid.NewGuid();

    public ReviewSellerApplicationUseCaseTests()
    {
        _unitOfWork = new Mock<IUnitOfWork>();
        _usersRepository = new Mock<IUsersRepository>();
        _sellersApplicationRepository = new Mock<ISellersApplicationRepository>();
        _transaction = new Mock<IDbContextTransaction>();
        _metricsService = new Mock<IMetricsService>();

        _httpContextAccessor = new HttpContextAccessor();

        _unitOfWork
            .SetupGet(x => x.UserRepository)
            .Returns(_usersRepository.Object);

        _unitOfWork
            .SetupGet(x => x.SellersApplicationRepository)
            .Returns(_sellersApplicationRepository.Object);

        _unitOfWork
            .Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(_transaction.Object);

        _transaction
            .Setup(x => x.CommitAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _sut = new ReviewSellerApplicationUseCase(
            _metricsService.Object,
            NullLogger<ReviewSellerApplicationUseCase>.Instance,
            _unitOfWork.Object,
            _httpContextAccessor);
    }

    private void Authenticate()
    {
        var context = new DefaultHttpContext();

        context.User = new ClaimsPrincipal(
            new ClaimsIdentity(
                new[]
                {
                    new Claim(
                        ClaimTypes.NameIdentifier,
                        _reviewerId.ToString())
                },
                "TestAuthentication"));

        _httpContextAccessor.HttpContext = context;
    }

    private RequestSellerVerificationDTO CreateRequest(
        ESellerApplicationStatus status = ESellerApplicationStatus.APPROVED)
    {
        return new RequestSellerVerificationDTO
        {
            Id = _applicationId,
            Status = status,
            Comments = "Application reviewed."
        };
    }

    private void SetupValidReviewer()
    {
        _usersRepository
            .Setup(x => x.ExistsByIdAsync(
                _reviewerId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
    }

    private void SetupPendingApplication()
    {
        _sellersApplicationRepository
            .Setup(x => x.GetStatusByIdAsync(
                _applicationId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(ESellerApplicationStatus.PENDING);
    }

    private void SetupSuccessfulReview()
    {
        _sellersApplicationRepository
            .Setup(x => x.ReviewReturningUserIdAsync(
                It.IsAny<RequestSellerVerificationDTO>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(_sellerId);
    }

    #region [Validation]

    [Fact]
    public async Task ExecuteAsync_Should_ReturnStatusNotAllowed_When_StatusIsNotAllowed()
    {
        var invalidStatus = Enum.GetValues<ESellerApplicationStatus>()
            .First(x => !SellerApplicationConstants.Allowed_Status_To_Review.Contains(x));

        var request = CreateRequest(invalidStatus);

        var result = await _sut.ExecuteAsync(request);

        Assert.True(result.IsT1);
        Assert.IsType<SellerApplicationStatusNotAllowedError>(result.AsT1);

        _usersRepository.Verify(
            x => x.ExistsByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);

        _sellersApplicationRepository.Verify(
            x => x.GetStatusByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ExecuteAsync_Should_ReturnUnauthorized_When_UserIsNotAuthenticated()
    {
        var request = CreateRequest();

        var result = await _sut.ExecuteAsync(request);

        Assert.True(result.IsT1);
        Assert.IsType<UserIsNotAuthorizedError>(result.AsT1);

        _usersRepository.Verify(
            x => x.ExistsByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ExecuteAsync_Should_ReturnUserNotFound_When_ReviewerDoesNotExist()
    {
        Authenticate();

        var request = CreateRequest();

        _usersRepository
            .Setup(x => x.ExistsByIdAsync(
                _reviewerId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var result = await _sut.ExecuteAsync(request);

        Assert.True(result.IsT1);
        Assert.IsType<UserNotFoundError>(result.AsT1);

        _sellersApplicationRepository.Verify(
            x => x.GetStatusByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);

        _unitOfWork.Verify(
            x => x.BeginTransactionAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ExecuteAsync_Should_ReturnApplicationNotFound_When_ApplicationDoesNotExist()
    {
        Authenticate();
        SetupValidReviewer();

        var request = CreateRequest();

        _sellersApplicationRepository
            .Setup(x => x.GetStatusByIdAsync(
                _applicationId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((ESellerApplicationStatus?)null);

        var result = await _sut.ExecuteAsync(request);

        Assert.True(result.IsT1);
        Assert.IsType<SellerApplicationNotFoundError>(result.AsT1);

        _unitOfWork.Verify(
            x => x.BeginTransactionAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ExecuteAsync_Should_ReturnAlreadyReviewed_When_ApplicationWasAlreadyReviewed()
    {
        Authenticate();
        SetupValidReviewer();

        var request = CreateRequest();

        _sellersApplicationRepository
            .Setup(x => x.GetStatusByIdAsync(
                _applicationId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(ESellerApplicationStatus.APPROVED);

        var result = await _sut.ExecuteAsync(request);

        Assert.True(result.IsT1);
        Assert.IsType<SellerApplicationAlreadyReviewedError>(result.AsT1);

        _unitOfWork.Verify(
            x => x.BeginTransactionAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    #endregion

    #region [Review]

    [Fact]
    public async Task ExecuteAsync_Should_ReturnDatabaseError_When_ReviewReturnsNull()
    {
        Authenticate();
        SetupValidReviewer();
        SetupPendingApplication();

        var request = CreateRequest();

        _sellersApplicationRepository
            .Setup(x => x.ReviewReturningUserIdAsync(
                request,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid?)null);

        var result = await _sut.ExecuteAsync(request);

        Assert.True(result.IsT1);
        Assert.IsType<DatabaseError>(result.AsT1);

        _transaction.Verify(
            x => x.CommitAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ExecuteAsync_Should_ReturnDatabaseError_When_ActivationFails()
    {
        Authenticate();
        SetupValidReviewer();
        SetupPendingApplication();
        SetupSuccessfulReview();

        var request = CreateRequest(ESellerApplicationStatus.APPROVED);

        _usersRepository
            .Setup(x => x.ActivateUserAsync(
                _sellerId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var result = await _sut.ExecuteAsync(request);

        Assert.True(result.IsT1);
        Assert.IsType<DatabaseError>(result.AsT1);

        _usersRepository.Verify(
            x => x.ActivateUserAsync(_sellerId, It.IsAny<CancellationToken>()),
            Times.Once);

        _transaction.Verify(
            x => x.CommitAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ExecuteAsync_Should_ReturnDatabaseError_When_InactivationFails()
    {
        Authenticate();
        SetupValidReviewer();
        SetupPendingApplication();
        SetupSuccessfulReview();

        var request = CreateRequest(ESellerApplicationStatus.REJECTED);

        _usersRepository
            .Setup(x => x.InactivateUserAsync(
                _sellerId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var result = await _sut.ExecuteAsync(request);

        Assert.True(result.IsT1);
        Assert.IsType<DatabaseError>(result.AsT1);

        _usersRepository.Verify(
            x => x.InactivateUserAsync(_sellerId, It.IsAny<CancellationToken>()),
            Times.Once);

        _transaction.Verify(
            x => x.CommitAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ExecuteAsync_Should_ApproveSeller_When_ApplicationIsApproved()
    {
        Authenticate();
        SetupValidReviewer();
        SetupPendingApplication();
        SetupSuccessfulReview();

        var request = CreateRequest(ESellerApplicationStatus.APPROVED);

        _usersRepository
            .Setup(x => x.ActivateUserAsync(
                _sellerId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var result = await _sut.ExecuteAsync(request);

        Assert.True(result.IsT0);
        Assert.True(result.AsT0);

        Assert.Equal(_reviewerId, request.ReviewedBy);

        _usersRepository.Verify(
            x => x.ActivateUserAsync(_sellerId, It.IsAny<CancellationToken>()),
            Times.Once);

        _usersRepository.Verify(
            x => x.InactivateUserAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);

        _transaction.Verify(
            x => x.CommitAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ExecuteAsync_Should_RejectSeller_When_ApplicationIsRejected()
    {
        Authenticate();
        SetupValidReviewer();
        SetupPendingApplication();
        SetupSuccessfulReview();

        var request = CreateRequest(ESellerApplicationStatus.REJECTED);

        _usersRepository
            .Setup(x => x.InactivateUserAsync(
                _sellerId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var result = await _sut.ExecuteAsync(request);

        Assert.True(result.IsT0);
        Assert.True(result.AsT0);

        Assert.Equal(_reviewerId, request.ReviewedBy);

        _usersRepository.Verify(
            x => x.InactivateUserAsync(_sellerId, It.IsAny<CancellationToken>()),
            Times.Once);

        _usersRepository.Verify(
            x => x.ActivateUserAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);

        _transaction.Verify(
            x => x.CommitAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    #endregion

    #region [Cancellation]

    [Fact]
    public async Task ExecuteAsync_Should_PropagateCancellationToken_When_ReviewingApplication()
    {
        Authenticate();

        var cancellationToken = new CancellationTokenSource().Token;

        var request = CreateRequest(ESellerApplicationStatus.APPROVED);

        _usersRepository
            .Setup(x => x.ExistsByIdAsync(_reviewerId, cancellationToken))
            .ReturnsAsync(true);

        _sellersApplicationRepository
            .Setup(x => x.GetStatusByIdAsync(_applicationId, cancellationToken))
            .ReturnsAsync(ESellerApplicationStatus.PENDING);

        _sellersApplicationRepository
            .Setup(x => x.ReviewReturningUserIdAsync(request, cancellationToken))
            .ReturnsAsync(_sellerId);

        _usersRepository
            .Setup(x => x.ActivateUserAsync(_sellerId, cancellationToken))
            .ReturnsAsync(true);

        var result = await _sut.ExecuteAsync(request, cancellationToken);

        Assert.True(result.IsT0);

        _usersRepository.Verify(
            x => x.ExistsByIdAsync(_reviewerId, cancellationToken),
            Times.Once);

        _sellersApplicationRepository.Verify(
            x => x.GetStatusByIdAsync(_applicationId, cancellationToken),
            Times.Once);

        _unitOfWork.Verify(
            x => x.BeginTransactionAsync(cancellationToken),
            Times.Once);

        _sellersApplicationRepository.Verify(
            x => x.ReviewReturningUserIdAsync(request, cancellationToken),
            Times.Once);

        _usersRepository.Verify(
            x => x.ActivateUserAsync(_sellerId, cancellationToken),
            Times.Once);

        _transaction.Verify(
            x => x.CommitAsync(cancellationToken),
            Times.Once);
    }

    #endregion
}
