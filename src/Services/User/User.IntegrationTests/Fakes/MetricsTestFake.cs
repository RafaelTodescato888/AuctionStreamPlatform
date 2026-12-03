using User.Domain.Enums;
using User.Domain.Interfaces.Services.Metrics;

namespace User.IntegrationTests.Fakes;

public sealed class MetricsTestFake : IMetricsService
{
    public void RecordTotalActivation(ERole role, EMetricsStatus status)
    {
    }

    public void RecordTotalLogin(EMetricsStatus status)
    {
    }

    public void RecordTotalRegistration(ERole role, EMetricsStatus status)
    {
    }

    public void RecordTotalSellerApplicationReview(ESellerApplicationStatus sellerApplicationStatus, EMetricsStatus status)
    {
    }

    public void RecordTotalUpdateProfile(EMetricsStatus status)
    {
    }

    public void RecordTotalViewProfile(EMetricsStatus status)
    {
    }
}
