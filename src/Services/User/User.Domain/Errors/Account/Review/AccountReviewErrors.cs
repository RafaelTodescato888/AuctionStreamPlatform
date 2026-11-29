using CrossCutting.Errors.Base;
using Microsoft.AspNetCore.Http;

namespace User.Domain.Errors.Account.Review;

public record SellerApplicationStatusNotAllowedError() : BaseError("The selected status to review seller's application is not allowed.", nameof(SellerApplicationStatusNotAllowedError), StatusCodes.Status400BadRequest);
public record SellerApplicationNotFoundError() : BaseError("Seller Application not found.", nameof(SellerApplicationNotFoundError), StatusCodes.Status404NotFound);
public record SellerApplicationAlreadyReviewedError() : BaseError("Seller Application is already reviewed.", nameof(SellerApplicationAlreadyReviewedError), StatusCodes.Status400BadRequest);
