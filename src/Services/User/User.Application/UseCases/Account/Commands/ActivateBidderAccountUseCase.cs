using CrossCutting.Errors.Base;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OneOf;
using User.Domain.Constants.Configuration;
using User.Domain.Constants.Service;
using User.Domain.Dto.Account.Request;
using User.Domain.Dto.Account.Response;
using User.Domain.Enums;
using User.Domain.Errors.Account.Activation;
using User.Domain.Errors.Common;
using User.Domain.Errors.Common.Authentication;
using User.Domain.Helpers;
using User.Domain.Interfaces.UoW;
using User.Domain.Interfaces.UseCase.Account.Commands;

namespace User.Application.UseCases.Account.Commands;

public class ActivateBidderAccountUseCase(
    IHttpContextAccessor httpContextAccessor,
    ILogger<ActivateBidderAccountUseCase> logger,
    IUnitOfWork unitOfWork,
    IOptions<UserVerificationsConfig> options
) : IActivateBidderAccountUseCase
{
    public async Task<OneOf<bool, BaseError>> ActivateAsync(string code, CancellationToken cancellationToken = default)
    {
        var userId = SessionHelper.GetUserId(httpContextAccessor.HttpContext);

        if (!userId.HasValue)
        {
            var error = new UserIsNotAuthorizedError();

            logger.LogWarning("[{ClassName}] on [{ServiceName}] User is not authorized, ErrorCode: {ErrorCode}",
                nameof(ActivateBidderAccountUseCase), ServiceNameConstants.Name, error.HttpErrorCode);
            return error;
        }

        if (string.IsNullOrWhiteSpace(code))
        {
            return new CodeCanNotBeEmpty();
        }

        var userVerificationRequest = new RequestUserVerificationDTO(
            userId.Value,
            EVerificationType.EMAIL_CONFIRMATION,
            IsMarkedAsUsed: false);

        var userVerification = await unitOfWork.UsersVerificationRepository.GetAsync(userVerificationRequest, cancellationToken);

        var userVerificationValidationError = await ValidateAsync(userVerification, code, cancellationToken);
        if (userVerificationValidationError != null)
            return userVerificationValidationError;

        return await ActivateUserAsync(userId.Value, userVerification!.Id, cancellationToken);
    }

    private async Task<BaseError?> ValidateAsync(ResponseUserVerificationDTO? userVerification, string code, CancellationToken cancellationToken)
    {
        if (userVerification == null)
        {
            return new UserNotFoundError();
        }

        if (userVerification.ExpiresAt <= DateTime.UtcNow)
        {
            return new CodeExpiredError();
        }

        if (userVerification.Code != code)
        {
            if (userVerification.Attempts >= options.Value.MaxEmailConfirmationAttempts - 1)
            {
                return new AccountActivationMaxAttemptsReached();
            }

            if (!await unitOfWork.UsersVerificationRepository.IncrementAttemptsAsync(userVerification.Id, cancellationToken))
            {
                return new DatabaseError();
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
            return new DatabaseError();
        }

        if (!await unitOfWork.UserRepository.ActivateUserAsync(userId, cancellationToken))
        {
            return new DatabaseError();
        }

        await transaction.CommitAsync(cancellationToken);

        return true;
    }
}
