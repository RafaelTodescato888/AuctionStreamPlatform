using CrossCutting.Errors.Base;
using OneOf;
using User.Domain.Dto.Account.Request;

namespace User.Domain.Interfaces.UseCase.Account.Commands;

public interface IReviewSellerApplcationUseCase
{
    Task<OneOf<bool, BaseError>> ReviewAsync(RequestSellerVerificationDTO request, CancellationToken cancellationToken = default);
}
