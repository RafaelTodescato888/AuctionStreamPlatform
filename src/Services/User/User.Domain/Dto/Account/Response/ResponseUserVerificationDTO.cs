namespace User.Domain.Dto.Account.Response;

public record ResponseUserVerificationDTO(Guid Id, Guid UserId, string Code, int Attempts, DateTime ExpiresAt);
