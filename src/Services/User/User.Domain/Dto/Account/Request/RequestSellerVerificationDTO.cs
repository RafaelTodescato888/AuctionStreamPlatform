using System.Text.Json.Serialization;
using User.Domain.Enums;

namespace User.Domain.Dto.Account.Request;

public class RequestSellerVerificationDTO
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public ESellerApplicationStatus Status { get; set; }
    public string? Comments { get; set; }

    [JsonIgnore]
    public Guid ReviewedBy { get; private set; }

    public void SetRevisorUserId(Guid revisorUserId)
    {
        ReviewedBy = revisorUserId;
    }
}

