using System.Diagnostics.Metrics;
using User.Domain.Constants.Service;
using User.Domain.Enums;
using User.Domain.Interfaces.Services.Metrics;

namespace User.Infrastructure.Services.Metrics;

internal sealed class MetricsService : IMetricsService
{
    private readonly Meter _meter;

    private readonly Counter<long> _totalRegistrationCounter;
    private readonly Counter<long> _totalActivationCounter;
    private readonly Counter<long> _totalSellerApplicationReviewCounter;
    private readonly Counter<long> _totalViewProfileCounter;
    private readonly Counter<long> _totalUpdateProfileCounter;
    private readonly Counter<long> _totalLoginCounter;

    public MetricsService()
    {
        _meter = new Meter(ServiceNameConstants.Name);

        _totalRegistrationCounter = _meter.CreateCounter<long>(
            "user_service.registration",
            unit: "{registration}",
            description: "Total number of user registrations"
        );

        _totalActivationCounter = _meter.CreateCounter<long>(
            "user_service.activation",
            unit: "{activation}",
            description: "Total number of user activations"
        );

        _totalSellerApplicationReviewCounter = _meter.CreateCounter<long>(
            "user_service.seller_application_review",
            unit: "{seller_application_review}",
            description: "Total number of seller application reviews"
        );

        _totalViewProfileCounter = _meter.CreateCounter<long>(
            "user_service.view_profile",
            unit: "{view_profile}",
            description: "Total number of profile views"
        );

        _totalUpdateProfileCounter = _meter.CreateCounter<long>(
            "user_service.update_profile",
            unit: "{update_profile}",
            description: "Total number of profile updates"
        );

        _totalLoginCounter = _meter.CreateCounter<long>(
            "user_service.login",
            unit: "{login}",
            description: "Total number of user logins"
        );
    }

    public void RecordTotalActivation(ERole role, EMetricsStatus status)
    {
        KeyValuePair<string, object?>[] tags =
        [
            new("role", role.ToString()),
            new("status", status.ToString())
        ];

        _totalActivationCounter.Add(1, tags);
    }

    public void RecordTotalLogin(EMetricsStatus status)
    {
        KeyValuePair<string, object?>[] tags =
        [
            new("status", status.ToString())
        ];

        _totalLoginCounter.Add(1, tags);
    }

    public void RecordTotalRegistration(ERole role, EMetricsStatus status)
    {
        KeyValuePair<string, object?>[] tags =
        [
            new("role", role.ToString()),
            new("status", status.ToString())
        ];

        _totalRegistrationCounter.Add(1, tags);
    }

    public void RecordTotalSellerApplicationReview(ESellerApplicationStatus sellerApplicationStatus, EMetricsStatus status)
    {
        KeyValuePair<string, object?>[] tags =
        [
            new("sellerApplicationStatus", sellerApplicationStatus.ToString()),
            new("status", status.ToString())
        ];

        _totalSellerApplicationReviewCounter.Add(1, tags);
    }

    public void RecordTotalUpdateProfile(EMetricsStatus status)
    {
        KeyValuePair<string, object?>[] tags =
        [
            new("status", status.ToString())
        ];

        _totalUpdateProfileCounter.Add(1, tags);
    }

    public void RecordTotalViewProfile(EMetricsStatus status)
    {
        KeyValuePair<string, object?>[] tags =
        [
            new("status", status.ToString())
        ];

        _totalViewProfileCounter.Add(1, tags);
    }
}
