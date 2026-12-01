using CrossCutting.Errors.Base;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using OneOf;
using System.Diagnostics;
using User.Domain.Constants.BusinessDomain;
using User.Domain.Constants.Service;
using User.Domain.Dto.Update.Request;
using User.Domain.Errors.Common;
using User.Domain.Errors.Common.Authentication;
using User.Domain.Helpers;
using User.Domain.Interfaces.UoW;
using User.Domain.Interfaces.UseCase.Update.Commands;

namespace User.Application.UseCases.Update.Commands;

internal sealed class UpdateProfileUserUseCase(
    IHttpContextAccessor httpContextAccessor,
    IUnitOfWork unitOfWork,
    ILogger<UpdateProfileUserUseCase> logger
) : IUpdateProfileUserUseCase
{
    public async Task<OneOf<bool, BaseError>> UpdateAsync(RequestUpdateProfileUserDTO request, CancellationToken cancellationToken)
    {
        var stopwatch = new Stopwatch();
        stopwatch.Start();
        logger.LogInformation("[{ClassName}] on [{ServiceName}] Attempting to update user profile", nameof(UpdateProfileUserUseCase), ServiceNameConstants.Name);
        var userId = SessionHelper.GetUserId(httpContextAccessor.HttpContext);
        if (!userId.HasValue)
        {
            var error = new UserIsNotAuthorizedError();

            logger.LogError("[{ClassName}] on [{ServiceName}] User is not authorized, ErrorCode: {ErrorCode}",
                nameof(UpdateProfileUserUseCase), ServiceNameConstants.Name, error.HttpErrorCode);

            return error;
        }

        var errorValidation = await ValidateAsync(request, userId.Value, cancellationToken);

        if (errorValidation != null)
            return errorValidation;

        if (!await unitOfWork.UsersProfileRepository.UpdateAsync(request, userId.Value, cancellationToken))
        {
            var error = new DatabaseError();

            logger.LogError("[{ClassName}] on [{ServiceName}] Failed to update user profile for user ID {UserId}, ErrorCode: {ErrorCode}",
                nameof(UpdateProfileUserUseCase), ServiceNameConstants.Name, userId.Value, error.HttpErrorCode);

            return error;
        }
        stopwatch.Stop();
        var elapsedMilliseconds = stopwatch.ElapsedMilliseconds;

        logger.LogInformation("[{ClassName}] on [{ServiceName}] User profile updated successfully for user ID {UserId} in {ElapsedMilliseconds} ms", nameof(UpdateProfileUserUseCase), ServiceNameConstants.Name, userId.Value, elapsedMilliseconds);

        return true;
    }

    private async Task<BaseError?> ValidateAsync(RequestUpdateProfileUserDTO request, Guid userId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            var error = new NameIsRequiredError();

            logger.LogWarning("[{ClassName}] on [{ServiceName}] name is required, ErrorCode: {ErrorCode}",
                nameof(UpdateProfileUserUseCase), ServiceNameConstants.Name, error.HttpErrorCode);

            return error;
        }

        if (request.Name.Length > UserConstants.MaxNameLength)
        {
            var error = new NameIsTooLongError(UserConstants.MaxNameLength);

            logger.LogWarning("[{ClassName}] on [{ServiceName}] name is too long, ErrorCode: {ErrorCode}",
                nameof(UpdateProfileUserUseCase), ServiceNameConstants.Name, error.HttpErrorCode);

            return error;
        }

        if (!string.IsNullOrWhiteSpace(request.Bio) && request.Bio.Length > UserConstants.MaxBioLength)
        {
            var error = new BioIsTooLongError(UserConstants.MaxBioLength);

            logger.LogWarning("[{ClassName}] on [{ServiceName}] bio is too long, ErrorCode: {ErrorCode}",
                nameof(UpdateProfileUserUseCase), ServiceNameConstants.Name, error.HttpErrorCode);

            return error;
        }

        if (!await unitOfWork.UsersProfileRepository.ExistsByUserIdAsync(userId, cancellationToken))
        {
            var error = new UserNotFoundError();

            logger.LogWarning("[{ClassName}] on [{ServiceName}] user not found, ErrorCode: {ErrorCode}",
                nameof(UpdateProfileUserUseCase), ServiceNameConstants.Name, error.HttpErrorCode);

            return error;
        }

        return null;
    }
}
