using User.Domain.Dto.Account.Request;
using User.Domain.Entities;
using User.Domain.Enums;
using User.Domain.Interfaces.Repositories.Base;

namespace User.Domain.Interfaces.Repositories.SellerApplication;

public interface ISellersApplicationRepository : IBaseRepository<SellersApplication>
{
    Task<ESellerApplicationStatus?> GetStatusByIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<Guid?> CreateAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<Guid?> ReviewReturningUserIdAsync(RequestSellerVerificationDTO request, CancellationToken cancellationToken = default);
}
