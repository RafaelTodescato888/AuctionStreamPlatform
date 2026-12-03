using CrossCutting.Errors.Base;
using CrossCutting.Extensions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OneOf;
using System.Diagnostics;
using User.Application.UseCases.Profile.Queries;
using User.Domain.Constants.Configuration;
using User.Domain.Constants.Service;
using User.Domain.Dto.Account.Request;
using User.Domain.Dto.Account.Response;
using User.Domain.Enums;
using User.Domain.Errors.Account.Activation;
using User.Domain.Errors.Common;
using User.Domain.Errors.Common.Authentication;
using User.Domain.Helpers;
using User.Domain.Interfaces.Services.Metrics;
using User.Domain.Interfaces.UoW;
using User.Domain.Interfaces.UseCase.Account.Commands;

namespace User.Application.UseCases.Account.Commands;

public class ActivateBidderAccountUseCase(
    IMetricsService metricsService,
    IHttpContextAccessor httpContextAccessor,
    ILogger<ActivateBidderAccountUseCase> logger,
    IUnitOfWork unitOfWork,
    IOptions<UserVerificationsConfig> options
) : IActivateBidderAccountUseCase
{
    public async Task<OneOf<bool, BaseError>> ActivateAsync(string code, CancellationToken cancellationToken = default)
    {
        var stopwatch = new Stopwatch();
        stopwatch.Start();
        logger.LogInformation("[{ClassName}] on [{ServiceName}] Activation requested using code: {Code}", nameof(ActivateBidderAccountUseCase), ServiceNameConstants.Name, code);
        var userId = SessionHelper.GetUserId(httpContextAccessor.HttpContext);

        if (!userId.HasValue)
        {
            metricsService.RecordTotalActivation(ERole.BIDDER, EMetricsStatus.ERROR);

            var error = new UserIsNotAuthorizedError();

            logger.LogError("[{ClassName}] on [{ServiceName}] User is not authorized, ErrorCode: {ErrorCode}",
                nameof(ActivateBidderAccountUseCase), ServiceNameConstants.Name, error.HttpErrorCode);
            return error;
        }

        if (string.IsNullOrWhiteSpace(code))
        {
            metricsService.RecordTotalActivation(ERole.BIDDER, EMetricsStatus.ERROR);

            var error = new CodeCanNotBeEmpty();

            logger.LogError("[{ClassName}] on [{ServiceName}] Code can not be empty, ErrorCode: {ErrorCode}",
                nameof(ActivateBidderAccountUseCase), ServiceNameConstants.Name, error.HttpErrorCode);
            return error;
        }

        var userVerificationRequest = new RequestUserVerificationDTO(
            userId.Value,
            EVerificationType.EMAIL_CONFIRMATION,
            IsMarkedAsUsed: false);

        var userVerification = await unitOfWork.UsersVerificationRepository.GetAsync(userVerificationRequest, cancellationToken);

        var userVerificationValidationError = await ValidateAsync(userVerification, code, cancellationToken);
        if (userVerificationValidationError != null)
            return userVerificationValidationError;

        var activationResult = await ActivateUserAsync(userId.Value, userVerification!.Id, cancellationToken);

        if (activationResult.IsError())
        {
            return activationResult.GetError();
        }

        stopwatch.Stop();

        var elapsedMilliseconds = stopwatch.ElapsedMilliseconds;

        logger.LogInformation("[{ClassName}] on [{ServiceName}] Activation bidder account completed successfully for user ID {UserId} in {ElapsedMilliseconds} ms", nameof(ActivateBidderAccountUseCase), ServiceNameConstants.Name, userId.Value, elapsedMilliseconds);

        return activationResult.GetValue();
    }

    private async Task<BaseError?> ValidateAsync(ResponseUserVerificationDTO? userVerification, string code, CancellationToken cancellationToken)
    {
        if (userVerification == null)
        {
            metricsService.RecordTotalActivation(ERole.BIDDER, EMetricsStatus.ERROR);

            var error = new UserNotFoundError();

            logger.LogError("[{ClassName}] on [{ServiceName}] User not found, ErrorCode: {ErrorCode}",
                nameof(ActivateBidderAccountUseCase), ServiceNameConstants.Name, error.HttpErrorCode);

            return error;
        }

        if (userVerification.ExpiresAt <= DateTime.UtcNow)
        {
            metricsService.RecordTotalActivation(ERole.BIDDER, EMetricsStatus.ERROR);

            var error = new CodeExpiredError();

            logger.LogError("[{ClassName}] on [{ServiceName}] Code expired, ErrorCode: {ErrorCode}",
                nameof(ActivateBidderAccountUseCase), ServiceNameConstants.Name, error.HttpErrorCode);

            return error;
        }

        if (userVerification.Code != code)
        {
            if (userVerification.Attempts >= options.Value.MaxEmailConfirmationAttempts - 1)
            {
                metricsService.RecordTotalActivation(ERole.BIDDER, EMetricsStatus.ERROR);

                var error = new AccountActivationMaxAttemptsReached();

                logger.LogError("[{ClassName}] on [{ServiceName}] Max attempts reached, ErrorCode: {ErrorCode}",
                    nameof(ActivateBidderAccountUseCase), ServiceNameConstants.Name, error.HttpErrorCode);

                return error;
            }

            if (!await unitOfWork.UsersVerificationRepository.IncrementAttemptsAsync(userVerification.Id, cancellationToken))
            {
                metricsService.RecordTotalActivation(ERole.BIDDER, EMetricsStatus.ERROR);

                var error = new DatabaseError();

                logger.LogError("[{ClassName}] on [{ServiceName}] Failed to increment attempts, ErrorCode: {ErrorCode}",
                    nameof(ActivateBidderAccountUseCase), ServiceNameConstants.Name, error.HttpErrorCode);

                return error;
            }

            return new CodeIsInvalidError();
        }

        return null;
    }

    private async Task<OneOf<bool,BaseError>> ActivateUserAsync(Guid userId, Guid userVerificationId, CancellationToken cancellationToken = default)
    {
        using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);

        if (!await unitOfWork.UsersVerificationRepository.MarkAsUsedAsync(userVerificationId, cancellationToken))
        {
            metricsService.RecordTotalActivation(ERole.BIDDER, EMetricsStatus.ERROR);

            var error = new DatabaseError();

            logger.LogError("[{ClassName}] on [{ServiceName}] Failed to mark verification as used, ErrorCode: {ErrorCode}",
                nameof(ActivateBidderAccountUseCase), ServiceNameConstants.Name, error.HttpErrorCode);

            return new DatabaseError();
        }

        if (!await unitOfWork.UserRepository.ActivateUserAsync(userId, cancellationToken))
        {
            metricsService.RecordTotalActivation(ERole.BIDDER, EMetricsStatus.ERROR);

            var error = new DatabaseError();
            logger.LogError("[{ClassName}] on [{ServiceName}] Failed to activate user, ErrorCode: {ErrorCode}",
                nameof(ActivateBidderAccountUseCase), ServiceNameConstants.Name, error.HttpErrorCode);

            return new DatabaseError();
        }

        await transaction.CommitAsync(cancellationToken);

        metricsService.RecordTotalActivation(ERole.BIDDER, EMetricsStatus.SUCCESS);

        return true;
    }
}
