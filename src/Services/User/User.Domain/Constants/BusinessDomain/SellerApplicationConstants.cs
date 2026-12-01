using User.Domain.Enums;

namespace User.Domain.Constants.BusinessDomain;

public static class SellerApplicationConstants
{
    public static readonly HashSet<ESellerApplicationStatus> Allowed_Status_To_Review = [
        ESellerApplicationStatus.APPROVED,
        ESellerApplicationStatus.REJECTED
    ];
}
