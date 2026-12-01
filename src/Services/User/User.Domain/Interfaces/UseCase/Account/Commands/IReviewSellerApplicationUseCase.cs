using CrossCutting.Errors.Base;
using OneOf;
using User.Domain.Dto.Account.Request;

namespace User.Domain.Interfaces.UseCase.Account.Commands;

public interface IReviewSellerApplicationUseCase
{
    Task<OneOf<bool, BaseError>> ExecuteAsync(RequestSellerVerificationDTO request, CancellationToken cancellationToken = default);
}
