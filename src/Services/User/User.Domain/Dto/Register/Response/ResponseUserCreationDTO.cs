using User.Domain.Enums;

namespace User.Domain.Dto.Register.Response;

public record ResponseUserCreationDTO(Guid Id, ERole Role, EUserStatus Status);
