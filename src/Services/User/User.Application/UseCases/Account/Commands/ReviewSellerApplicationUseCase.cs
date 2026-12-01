using CrossCutting.Errors.Base;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using OneOf;
using System.Reflection.Metadata.Ecma335;
using User.Domain.Constants.BusinessDomain;
using User.Domain.Constants.Service;
using User.Domain.Dto.Account.Request;
using User.Domain.Enums;
using User.Domain.Errors.Account.Review;
using User.Domain.Errors.Common;
using User.Domain.Errors.Common.Authentication;
using User.Domain.Helpers;
using User.Domain.Interfaces.UoW;
using User.Domain.Interfaces.UseCase.Account.Commands;

namespace User.Application.UseCases.Account.Commands;

public class ReviewSellerApplicationUseCase(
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
            return new SellerApplicationStatusNotAllowedError();
        }

        if (!userId.HasValue)
        {
            var error = new UserIsNotAuthorizedError();

            logger.LogWarning("[{ClassName}] on [{ServiceName}] User is not authorized, ErrorCode: {ErrorCode}",
                nameof(ReviewSellerApplicationUseCase), ServiceNameConstants.Name, error.HttpErrorCode);
            return error;
        }

        if (!await unitOfWork.UserRepository.ExistsByIdAsync(userId.Value, cancellationToken))
        {
            return new UserNotFoundError();
        }

        request.SetRevisorUserId(userId.Value);

        var currentSellerApplicationStatus = await unitOfWork.SellersApplicationRepository.GetStatusByIdAsync(request.Id, cancellationToken);

        if (!currentSellerApplicationStatus.HasValue)
        {
            return new SellerApplicationNotFoundError();
        }

        if (SellerApplicationConstants.Allowed_Status_To_Review.Contains(currentSellerApplicationStatus.Value))
        {
            return new SellerApplicationAlreadyReviewedError();
        }

        return null;
    }

    private async Task<OneOf<bool, BaseError>> ReviewAsync(RequestSellerVerificationDTO request, CancellationToken cancellationToken)
    {
        using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);

        var userId = await unitOfWork.SellersApplicationRepository.ReviewReturningUserIdAsync(request, cancellationToken);
        if (!userId.HasValue)
        {
            return new DatabaseError();
        }

        if(request.Status == ESellerApplicationStatus.APPROVED &&
            !await unitOfWork.UserRepository.ActivateUserAsync(userId.Value, cancellationToken))
        {
            return new DatabaseError();
        }

        if (request.Status == ESellerApplicationStatus.REJECTED &&
            !await unitOfWork.UserRepository.InactivateUserAsync(userId.Value, cancellationToken))
        {
            return new DatabaseError();
        }

        await transaction.CommitAsync(cancellationToken);

        return true;
    }
}
