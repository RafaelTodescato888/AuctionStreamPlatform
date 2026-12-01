using CrossCutting.Errors.Base;
using Microsoft.AspNetCore.Http;

namespace User.Domain.Errors.Common;

public record UserNotFoundError() : BaseError("User not found.", nameof(UserNotFoundError), StatusCodes.Status404NotFound);
public record NameIsRequiredError() : BaseError("Name is required.", nameof(BaseError), StatusCodes.Status400BadRequest);
public record NameIsTooLongError(int MaxSize) : BaseError($"Name should be at most {MaxSize} characters long.", nameof(NameIsTooLongError), StatusCodes.Status400BadRequest);
public record BioIsTooLongError(int MaxSize) : BaseError($"Bio should be at most {MaxSize} characters long.", nameof(BioIsTooLongError), StatusCodes.Status400BadRequest);
