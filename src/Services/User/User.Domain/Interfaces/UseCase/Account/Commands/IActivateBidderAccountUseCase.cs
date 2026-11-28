using CrossCutting.Errors.Base;
using OneOf;

namespace User.Domain.Interfaces.UseCase.Account.Commands;

public interface IActivateBidderAccountUseCase
{
    Task<OneOf<bool, BaseError>> ActivateAsync(string code, CancellationToken cancellationToken = default);
}
