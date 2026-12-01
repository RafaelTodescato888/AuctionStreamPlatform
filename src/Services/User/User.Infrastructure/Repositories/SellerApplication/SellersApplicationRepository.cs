using Microsoft.EntityFrameworkCore;
using User.Domain.Dto.Account.Request;
using User.Domain.Entities;
using User.Domain.Enums;
using User.Domain.Interfaces.Repositories.SellerApplication;
using User.Infrastructure.Context;
using User.Infrastructure.Repositories.Base;

namespace User.Infrastructure.Repositories.SellerApplication;

internal sealed class SellersApplicationRepository(UserContext context) :
    BaseRepository<SellersApplication>(context), ISellersApplicationRepository
{
    public async Task<Guid?> CreateAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var sellerApplication = SellersApplication.Create(userId);

        await context.SellersApplications.AddAsync(sellerApplication, cancellationToken);

        await context.SaveChangesAsync(cancellationToken);

        return sellerApplication?.Id;
    }

    public Task<ESellerApplicationStatus?> GetStatusByIdAsync(Guid Id, CancellationToken cancellationToken = default)
    {
        return GetAll(sa => sa.Id == Id)
            .Select(sa => (ESellerApplicationStatus?) sa.Status)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<Guid?> ReviewReturningUserIdAsync(RequestSellerVerificationDTO request, CancellationToken cancellationToken = default)
    {
        var sellerApplication = await FirstOrDefaultAsync(sa => sa.Id == request.Id, cancellationToken);

        if (sellerApplication == null)
            return null;

        sellerApplication.Review(request);

        await context.SaveChangesAsync(cancellationToken);

        return sellerApplication.UserId;
    }
}
