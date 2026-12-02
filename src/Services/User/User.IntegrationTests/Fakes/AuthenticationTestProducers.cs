using CrossCutting.Errors.Base;
using OneOf;
using User.Domain.Dto.Register.Request;
using User.Domain.Dto.Register.Response;
using User.Domain.Interfaces.Kafka.Producers.Register;

namespace User.IntegrationTests.Fakes;

public sealed class FakeRegisterBidderProducer : IRegisterBidderProducer
{
    public Task<OneOf<bool, BaseError>> ProduceAsync(
        ResponseGenerateUserVerificationDTO request,
        string email,
        string token,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult<OneOf<bool, BaseError>>(true);
    }
}

public sealed class FakeRegisterSellerProducer : IRegisterSellerProducer
{
    public Task<OneOf<bool, BaseError>> ProduceAsync(
        RequestSellerCreationProducerDTO request,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult<OneOf<bool, BaseError>>(true);
    }
}