using CrossCutting.Errors.Base;
using CrossCutting.Extensions;
using Microsoft.Extensions.Logging;
using OneOf;
using System.Diagnostics;
using User.Application.UseCases.Register.Seller.Commands;
using User.Domain.Constants.BusinessDomain;
using User.Domain.Constants.Service;
using User.Domain.Dto.Login.Request;
using User.Domain.Dto.Login.Response;
using User.Domain.Enums;
using User.Domain.Errors.Login;
using User.Domain.Interfaces.Services.Authentication.Login;
using User.Domain.Interfaces.Services.Authentication.Register;
using User.Domain.Interfaces.Services.Metrics;
using User.Domain.Interfaces.UoW;
using User.Domain.Interfaces.UseCase.Login.Commands;

namespace User.Application.UseCases.Login.Commands;

internal sealed class LoginUseCase(
    IMetricsService metricsService,
    IUnitOfWork unitOfWork,
    IPasswordHashService passwordHashService,
    IGenerateTokenService generateTokenService,
    ILoginWrongPasswordUseCase loginWrongPasswordUseCase,
    ILogger<LoginUseCase> logger
) : ILoginUseCase
{
    public async Task<OneOf<ResponseUserLoginDTO, BaseError>> LoginAsync(RequestUserLoginDTO content, CancellationToken cancellationToken = default)
    {
        var stopwatch = new Stopwatch();
        stopwatch.Start();
        logger.LogInformation("Executing [{ClassName}] on [{ServiceName}] User {Email} is trying to login", nameof(LoginUseCase), ServiceNameConstants.Name, content.Email);

        var errorValidation = Validate(content);

        if (errorValidation != null)
            return errorValidation;

        var hashPassword = passwordHashService.GenerateHash(content.Password);
        content.HashPassword(hashPassword);

        var userToLogin = await GetUserByCredentials(content, cancellationToken);
        if (userToLogin.IsError())
        {
            metricsService.RecordTotalLogin(EMetricsStatus.ERROR);
            logger.LogInformation("Executing [{ClassName}] on [{ServiceName}] Failed validation: {ValidationError} for user {Email}, ErrorCode {ErrorCode}",
                nameof(LoginUseCase),
                ServiceNameConstants.Name,
                userToLogin.GetError().Message,
                content.Email,
                userToLogin.GetError().HttpErrorCode);

            return userToLogin.GetError();
        }

        var userToLoginInformations = userToLogin.GetValue();
        var refreshTokenInformations = generateTokenService.GenerateRefreshToken();

        using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);

        if (!await unitOfWork.UsersSessionRepository.UpsertAsync(refreshTokenInformations, userToLoginInformations.Id, cancellationToken))
        {
            metricsService.RecordTotalLogin(EMetricsStatus.ERROR);
            var error = new DatabaseError();

            logger.LogInformation("Executing [{ClassName}] on [{ServiceName}] failed during Session Generation, ErrorCode {ErrorCode}",
                nameof(LoginUseCase),
                ServiceNameConstants.Name,
                error.HttpErrorCode);

            return error;
        }

        if (!await unitOfWork.UserRepository.ResetLoginAttemptsAsync(userToLoginInformations.Id, cancellationToken))
        {
            metricsService.RecordTotalLogin(EMetricsStatus.ERROR);
            var error = new DatabaseError();
            logger.LogInformation("Executing [{ClassName}] on [{ServiceName}] failed during login attempts reset, ErrorCode {ErrorCode}",
                nameof(LoginUseCase),
                ServiceNameConstants.Name,
                error.HttpErrorCode);

            return error;
        }

        await transaction.CommitAsync(cancellationToken);

        metricsService.RecordTotalLogin(EMetricsStatus.SUCCESS);

        stopwatch.Stop();
        var elapsedMilliseconds = stopwatch.ElapsedMilliseconds;

        logger.LogInformation("Executed [{ClassName}] on [{ServiceName}] User: [Id: {Id}, Name: {Name}, Role: {Role}] logged successfully in {ElapsedMilliseconds} ms",
            nameof(RegisterSellerUseCase),
            ServiceNameConstants.Name,
            userToLoginInformations.Id,
            userToLoginInformations.Name,
            userToLoginInformations.Role.ToString(),
            elapsedMilliseconds);

        return new ResponseUserLoginDTO(generateTokenService.GenerateToken(userToLoginInformations), refreshTokenInformations.RefreshToken);
    }

    private async Task<OneOf<RequestGenerateTokenDTO, BaseError>> GetUserByCredentials(RequestUserLoginDTO content, CancellationToken cancellationToken = default)
    {
        var userToLogin = await unitOfWork.UserRepository.GetUserByCredentialsAsync(content, cancellationToken);
        if (userToLogin == null)
        {
            var error = new UserOrPasswordIsIncorrectError();

            logger.LogError("[{ClassName}] on [{ServiceName}] User or password is incorrect for email {Email}, ErrorCode: {ErrorCode}",
                nameof(LoginUseCase), ServiceNameConstants.Name, content.Email, error.HttpErrorCode);

            return error;
        }

        if (UserConstants.BlockedUserStatuses.Contains(userToLogin.User.Status))
        {
            var error = new UserIsBannedError();

            logger.LogError("[{ClassName}] on [{ServiceName}] User is banned for email {Email}, ErrorCode: {ErrorCode}",
                nameof(LoginUseCase), ServiceNameConstants.Name, content.Email, error.HttpErrorCode);

            return error;
        }

        if (UserConstants.ByRevisionUserStatuses.Contains(userToLogin.User.Status))
        {
            var error = new UserIsOnRevisionError();
            logger.LogError("[{ClassName}] on [{ServiceName}] User is on revision for email {Email}, ErrorCode: {ErrorCode}",
                nameof(LoginUseCase), ServiceNameConstants.Name, content.Email, error.HttpErrorCode);

            return error;
        }

        if (userToLogin.HashPassword != content.Password)
        {
            var error = await loginWrongPasswordUseCase.IncrementFailedLoginAttemptsOrBlockUserAsync(userToLogin.User.Id, userToLogin.FailedLoginAttempts, cancellationToken);

            logger.LogError("[{ClassName}] on [{ServiceName}] User or password is incorrect for email {Email}, ErrorCode: {ErrorCode}",
                nameof(LoginUseCase), ServiceNameConstants.Name, content.Email, error.HttpErrorCode);

            return error;
        }

        return userToLogin.User;
    }

    private BaseError? Validate(RequestUserLoginDTO content)
    {
        if (string.IsNullOrWhiteSpace(content.Email))
        {
            metricsService.RecordTotalLogin(EMetricsStatus.ERROR);
            var error = new UserEmailIsRequiredError();

            logger.LogWarning("[{ClassName}] on [{ServiceName}] Email is required for email {Email}, ErrorCode: {ErrorCode}",
                nameof(LoginUseCase), ServiceNameConstants.Name, content.Email, error.HttpErrorCode);

            return error;
        }

        if (string.IsNullOrWhiteSpace(content.Password))
        {
            metricsService.RecordTotalLogin(EMetricsStatus.ERROR);
            var error = new UserPasswordIsRequiredError();

            logger.LogWarning("[{ClassName}] on [{ServiceName}] Password is required for email {Email}, ErrorCode: {ErrorCode}",
                nameof(LoginUseCase), ServiceNameConstants.Name, content.Email, error.HttpErrorCode);

            return error;
        }

        return null;
    }
}
