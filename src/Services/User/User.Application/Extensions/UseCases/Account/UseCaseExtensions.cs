using Microsoft.Extensions.DependencyInjection;
using User.Application.UseCases.Account.Commands;
using User.Domain.Interfaces.UseCase.Account.Commands;

namespace User.Application.Extensions.UseCases.Account;

public static class UseCaseExtensions
{
    public static IServiceCollection AddAccountUseCases(this IServiceCollection services)
    {
        services.AddTransient<IActivateBidderAccountUseCase, ActivateBidderAccountUseCase>();
        services.AddTransient<IReviewSellerApplicationUseCase, ReviewSellerApplicationUseCase>();

        return services;
    }
}
