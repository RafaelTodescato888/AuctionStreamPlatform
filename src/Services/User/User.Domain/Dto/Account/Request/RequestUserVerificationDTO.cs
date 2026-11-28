using User.Domain.Enums;

namespace User.Domain.Dto.Account.Request;

public record RequestUserVerificationDTO(Guid UserId, EVerificationType VerificationType, bool IsMarkedAsUsed);
