using CrossCutting.Errors.Base;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using User.Domain.Dto.Account.Request;
using User.Domain.Interfaces.UseCase.Account.Commands;

namespace User.WebApi.Endpoints;

internal static class AccountEndpoints
{
    internal static IEndpointRouteBuilder MapAccountEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var root = endpoints.MapGroup("account")
            .WithTags();

        root.MapPatch("bidder/activate", async (
            [FromServices] IActivateBidderAccountUseCase useCase,
            [FromQuery] string code,
            CancellationToken cancellationToken = default
        ) =>
        {
            var result = await useCase.ActivateAsync(code, cancellationToken);

            return result.Match(
                activated => Results.Ok(activated),
                error => Results.Json(error, statusCode: error.HttpErrorCode)
            );
        })
            .Produces<bool>(StatusCodes.Status200OK)
            .Produces<BaseError>(StatusCodes.Status400BadRequest)
            .Produces<BaseError>(StatusCodes.Status403Forbidden)
            .Produces<BaseError>(StatusCodes.Status404NotFound)
            .Produces<BaseError>(StatusCodes.Status423Locked)
            .Produces<BaseError>(StatusCodes.Status500InternalServerError);

        root.MapPatch("seller/review", async (
            [FromServices] IReviewSellerApplicationUseCase useCase,
            [FromBody] RequestSellerVerificationDTO body,
            CancellationToken cancellationToken = default
        ) =>
        {
            var result = await useCase.ExecuteAsync(body, cancellationToken);

            return result.Match(
                activated => Results.Ok(activated),
                error => Results.Json(error, statusCode: error.HttpErrorCode)
            );
        })
            .Produces<bool>(StatusCodes.Status200OK)
            .Produces<BaseError>(StatusCodes.Status400BadRequest)
            .Produces<BaseError>(StatusCodes.Status403Forbidden)
            .Produces<BaseError>(StatusCodes.Status404NotFound)
            .Produces<BaseError>(StatusCodes.Status500InternalServerError);

        return endpoints;
    }
}
