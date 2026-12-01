using User.Domain.Dto.Account.Request;
using User.Domain.Enums;

namespace User.UnitTests.Domain.Dto.Account.Request;

public class RequestUserVerificationDTOTests
{
    [Fact]
    public void Constructor_Should_InitializeProperties()
    {
        var userId = Guid.NewGuid();

        var dto = new RequestUserVerificationDTO(
            userId,
            EVerificationType.EMAIL_CONFIRMATION,
            false);

        Assert.Equal(userId, dto.UserId);
        Assert.Equal(EVerificationType.EMAIL_CONFIRMATION, dto.VerificationType);
        Assert.False(dto.IsMarkedAsUsed);
    }

    [Fact]
    public void Constructor_Should_AllowMarkedAsUsed()
    {
        var dto = new RequestUserVerificationDTO(
            Guid.NewGuid(),
            EVerificationType.EMAIL_CONFIRMATION,
            true);

        Assert.True(dto.IsMarkedAsUsed);
    }

    [Fact]
    public void Record_Should_BeEqual_WhenPropertiesAreEqual()
    {
        var userId = Guid.NewGuid();

        var first = new RequestUserVerificationDTO(
            userId,
            EVerificationType.EMAIL_CONFIRMATION,
            false);

        var second = new RequestUserVerificationDTO(
            userId,
            EVerificationType.EMAIL_CONFIRMATION,
            false);

        Assert.Equal(first, second);
    }

    [Fact]
    public void Record_Should_NotBeEqual_WhenPropertiesAreDifferent()
    {
        var first = new RequestUserVerificationDTO(
            Guid.NewGuid(),
            EVerificationType.EMAIL_CONFIRMATION,
            false);

        var second = first with
        {
            IsMarkedAsUsed = true
        };

        Assert.NotEqual(first, second);
    }

    [Fact]
    public void With_Should_CreateNewInstanceWithUpdatedProperty()
    {
        var userId = Guid.NewGuid();

        var original = new RequestUserVerificationDTO(
            userId,
            EVerificationType.EMAIL_CONFIRMATION,
            false);

        var updated = original with
        {
            IsMarkedAsUsed = true
        };

        Assert.True(updated.IsMarkedAsUsed);
        Assert.False(original.IsMarkedAsUsed);
        Assert.Equal(userId, updated.UserId);
        Assert.Equal(original.VerificationType, updated.VerificationType);
    }
}
