using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;
using User.Domain.Dto.Account.Request;
using User.Domain.Dto.Account.Response;
using User.Domain.Dto.Register.Request;
using User.Domain.Entities;
using User.Domain.Interfaces.Repositories.UserVerification;
using User.Infrastructure.Context;
using User.Infrastructure.Repositories.Base;

namespace User.Infrastructure.Repositories.UserVerification;

internal sealed class UsersVerificationRepository(UserContext context) :
    BaseRepository<UsersVerification>(context), IUsersVerificationRepository
{
    public Task<ResponseUserVerificationDTO?> GetAsync(RequestUserVerificationDTO request, CancellationToken cancellationToken = default)
    {
        return GetAll(uv => uv.UserId == request.UserId &&
            uv.Type == request.VerificationType &&
            uv.UsedAt.HasValue == request.IsMarkedAsUsed
            ).Select(uv => new ResponseUserVerificationDTO(uv.Id, uv.UserId, uv.CodeHash, uv.Attempts, uv.ExpiresAt))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> IncrementAttemptsAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var currentVerification = await context.UsersVerifications
            .FirstOrDefaultAsync(v => v.Id == id, cancellationToken);

        currentVerification?.IncrementAttempts();

        await context.SaveChangesAsync(cancellationToken);

        return true;
    }

    public async Task<bool> MarkAsUsedAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var currentVerification = await context.UsersVerifications
            .FirstOrDefaultAsync(v => v.Id == id, cancellationToken);

        currentVerification?.MarkAsUsed();

        await context.SaveChangesAsync(cancellationToken);

        return true;
    }

    public async Task<bool> UpsertAsync(RequestGenerateUserVerificationDTO request, CancellationToken cancellationToken = default)
    {
        var currentVerification = context.UsersVerifications
            .FirstOrDefault(v => v.UserId == request.UserId && v.Type == request.Type && v.UsedAt == null);

        currentVerification?.MarkAsUsed();

        var newVerification = UsersVerification.Create(
            request.UserId,
            request.Type,
            request.HashCode,
            request.ExpiresAt);

        await context.UsersVerifications.AddAsync(newVerification, cancellationToken);

        await context.SaveChangesAsync(cancellationToken);

        return true;
    }
}
