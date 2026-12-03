using User.Domain.Enums;

namespace User.Domain.Interfaces.Services.Metrics;

public interface IMetricsService
{
    void RecordTotalRegistration(ERole role, EMetricsStatus status);
    void RecordTotalActivation(ERole role, EMetricsStatus status);
    void RecordTotalSellerApplicationReview(ESellerApplicationStatus sellerApplicationStatus, EMetricsStatus status);
    void RecordTotalViewProfile(EMetricsStatus status);
    void RecordTotalUpdateProfile(EMetricsStatus status);
    void RecordTotalLogin(EMetricsStatus status);
}
