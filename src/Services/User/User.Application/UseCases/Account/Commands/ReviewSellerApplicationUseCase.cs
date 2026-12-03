using CrossCutting.Errors.Base;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using OneOf;
using User.Domain.Constants.BusinessDomain;
using User.Domain.Constants.Service;
using User.Domain.Dto.Account.Request;
using User.Domain.Enums;
using User.Domain.Errors.Account.Review;
using User.Domain.Errors.Common;
using User.Domain.Errors.Common.Authentication;
using User.Domain.Helpers;
using User.Domain.Interfaces.Services.Metrics;
using User.Domain.Interfaces.UoW;
using User.Domain.Interfaces.UseCase.Account.Commands;

namespace User.Application.UseCases.Account.Commands;

public class ReviewSellerApplicationUseCase(
    IMetricsService metricsService,
    ILogger<ReviewSellerApplicationUseCase> logger,
    IUnitOfWork unitOfWork,
    IHttpContextAccessor httpContextAccessor
) : IReviewSellerApplicationUseCase
{
    public async Task<OneOf<bool, BaseError>> ExecuteAsync(RequestSellerVerificationDTO request, CancellationToken cancellationToken = default)
    {
        var userId = SessionHelper.GetUserId(httpContextAccessor.HttpContext);

        var validationError = await ValidateAsync(request, userId, cancellationToken);
        if (validationError != null)
            return validationError;

        return await ReviewAsync(request, cancellationToken);
    }

    private async Task<BaseError?> ValidateAsync(RequestSellerVerificationDTO request, Guid? userId, CancellationToken cancellationToken)
    {
        if (!SellerApplicationConstants.Allowed_Status_To_Review.Contains(request.Status))
        {
            metricsService.RecordTotalSellerApplicationReview(request.Status, EMetricsStatus.ERROR);
            var error = new SellerApplicationStatusNotAllowedError();

            logger.LogError("[{ClassName}] on [{ServiceName}] Selected status {Status} is not allowed for review, ErrorCode: {ErrorCode}",
                nameof(ReviewSellerApplicationUseCase), ServiceNameConstants.Name, request.Status, error.HttpErrorCode);

            return error;
        }

        if (!userId.HasValue)
        {
            metricsService.RecordTotalSellerApplicationReview(request.Status, EMetricsStatus.ERROR);
            var error = new UserIsNotAuthorizedError();

            logger.LogError("[{ClassName}] on [{ServiceName}] User is not authorized, ErrorCode: {ErrorCode}",
                nameof(ReviewSellerApplicationUseCase), ServiceNameConstants.Name, error.HttpErrorCode);
            return error;
        }

        if (!await unitOfWork.UserRepository.ExistsByIdAsync(userId.Value, cancellationToken))
        {
            metricsService.RecordTotalSellerApplicationReview(request.Status, EMetricsStatus.ERROR);
            var error = new UserNotFoundError();

            logger.LogError("[{ClassName}] on [{ServiceName}] User with ID {UserId} not found, ErrorCode: {ErrorCode}",
                nameof(ReviewSellerApplicationUseCase), ServiceNameConstants.Name, userId.Value, error.HttpErrorCode);

            return error;
        }

        request.SetRevisorUserId(userId.Value);

        var currentSellerApplicationStatus = await unitOfWork.SellersApplicationRepository.GetStatusByIdAsync(request.Id, cancellationToken);

        if (!currentSellerApplicationStatus.HasValue)
        {
            metricsService.RecordTotalSellerApplicationReview(request.Status, EMetricsStatus.ERROR);
            var error = new SellerApplicationNotFoundError();

            logger.LogError("[{ClassName}] on [{ServiceName}] Seller application with ID {Id} not found, ErrorCode: {ErrorCode}",
                nameof(ReviewSellerApplicationUseCase), ServiceNameConstants.Name, request.Id, error.HttpErrorCode);

            return error;
        }

        if (SellerApplicationConstants.Allowed_Status_To_Review.Contains(currentSellerApplicationStatus.Value))
        {
            metricsService.RecordTotalSellerApplicationReview(request.Status, EMetricsStatus.ERROR);
            var error = new SellerApplicationAlreadyReviewedError();

            logger.LogError("[{ClassName}] on [{ServiceName}] Seller application with ID {Id} has already been reviewed, ErrorCode: {ErrorCode}",
                nameof(ReviewSellerApplicationUseCase), ServiceNameConstants.Name, request.Id, error.HttpErrorCode);

            return error;
        }

        return null;
    }

    private async Task<OneOf<bool, BaseError>> ReviewAsync(RequestSellerVerificationDTO request, CancellationToken cancellationToken)
    {
        using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);

        var userId = await unitOfWork.SellersApplicationRepository.ReviewReturningUserIdAsync(request, cancellationToken);
        if (!userId.HasValue)
        {
            metricsService.RecordTotalSellerApplicationReview(request.Status, EMetricsStatus.ERROR);
            var error = new DatabaseError();

            logger.LogError("[{ClassName}] on [{ServiceName}] Failed to review seller application for ID {Id}, ErrorCode: {ErrorCode}",
                nameof(ReviewSellerApplicationUseCase), ServiceNameConstants.Name, request.Id, error.HttpErrorCode);

            return error;
        }

        if(request.Status == ESellerApplicationStatus.APPROVED &&
            !await unitOfWork.UserRepository.ActivateUserAsync(userId.Value, cancellationToken))
        {
            metricsService.RecordTotalSellerApplicationReview(request.Status, EMetricsStatus.ERROR);
            var error = new DatabaseError();

            logger.LogError("[{ClassName}] on [{ServiceName}] Failed to activate user with ID {UserId}, ErrorCode: {ErrorCode}",
                nameof(ReviewSellerApplicationUseCase), ServiceNameConstants.Name, userId.Value, error.HttpErrorCode);

            return error;
        }

        if (request.Status == ESellerApplicationStatus.REJECTED &&
            !await unitOfWork.UserRepository.InactivateUserAsync(userId.Value, cancellationToken))
        {
            metricsService.RecordTotalSellerApplicationReview(request.Status, EMetricsStatus.ERROR);
            var error = new DatabaseError();

            logger.LogError("[{ClassName}] on [{ServiceName}] Failed to inactivate user with ID {UserId}, ErrorCode: {ErrorCode}",
                nameof(ReviewSellerApplicationUseCase), ServiceNameConstants.Name, userId.Value, error.HttpErrorCode);

            return error;
        }

        await transaction.CommitAsync(cancellationToken);

        metricsService.RecordTotalSellerApplicationReview(request.Status, EMetricsStatus.SUCCESS);

        return true;
    }
}
