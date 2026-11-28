using User.Domain.Dto.Account.Request;
using User.Domain.Dto.Account.Response;
using User.Domain.Dto.Register.Request;
using User.Domain.Entities;
using User.Domain.Interfaces.Repositories.Base;

namespace User.Domain.Interfaces.Repositories.UserVerification;

public interface IUsersVerificationRepository : IBaseRepository<UsersVerification>
{
    Task<bool> UpsertAsync(RequestGenerateUserVerificationDTO request, CancellationToken cancellationToken = default);
    Task<ResponseUserVerificationDTO?> GetAsync(RequestUserVerificationDTO request, CancellationToken cancellationToken = default);
    Task<bool> IncrementAttemptsAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> MarkAsUsedAsync(Guid id, CancellationToken cancellationToken = default);
}
