using User.Domain.Dto.Account.Response;

namespace User.UnitTests.Domain.DTO.Account.Response;

public class ResponseUserVerificationDTOTests
{
    [Fact]
    public void ResponseUserVerificationDTO_Should_Have_Valid_Properties()
    {
        Guid id = Guid.NewGuid();
        Guid userId = Guid.NewGuid();
        string code = "verification-code";
        int attempts = 3;
        DateTime expiresAt = DateTime.Now.AddMinutes(5);

        var dto = new ResponseUserVerificationDTO(id, userId, code, attempts, expiresAt);

        Assert.Equal(id, dto.Id);
        Assert.Equal(userId, dto.UserId);
        Assert.Equal(code, dto.Code);
        Assert.Equal(attempts, dto.Attempts);
        Assert.Equal(expiresAt, dto.ExpiresAt);
    }
}
