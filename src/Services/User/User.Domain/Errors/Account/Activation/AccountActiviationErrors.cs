using CrossCutting.Errors.Base;
using Microsoft.AspNetCore.Http;

namespace User.Domain.Errors.Account.Activation;

public record CodeCanNotBeEmpty() : BaseError("Code cannot be empty.", nameof(CodeCanNotBeEmpty), StatusCodes.Status400BadRequest);
public record CodeExpiredError() : BaseError("Code has expired.", nameof(CodeExpiredError), StatusCodes.Status400BadRequest);
public record CodeIsInvalidError() : BaseError("Code is invalid.", nameof(CodeIsInvalidError), StatusCodes.Status400BadRequest);
public record AccountActivationMaxAttemptsReached() : BaseError(
    "You have reached the max allowed attempts trying to activate your account. " +
    "Resend the code to your e-mail and try again",
    nameof(AccountActivationMaxAttemptsReached),
    StatusCodes.Status423Locked);
