using System.Text.Json;
using User.Domain.Dto.Account.Request;
using User.Domain.Enums;

namespace User.UnitTests.Domain.Dto.Account.Request;

public class RequestSellerVerificationDTOTests
{
    [Fact]
    public void Constructor_Should_InitializeDefaultValues()
    {
        var dto = new RequestSellerVerificationDTO();

        Assert.Equal(Guid.Empty, dto.Id);
        Assert.Equal(default, dto.Status);
        Assert.Null(dto.Comments);
        Assert.Equal(Guid.Empty, dto.ReviewedBy);
    }

    [Fact]
    public void Properties_Should_SetAndGetValues()
    {
        var id = Guid.NewGuid();

        var dto = new RequestSellerVerificationDTO
        {
            Id = id,
            Status = ESellerApplicationStatus.APPROVED,
            Comments = "Application approved."
        };

        Assert.Equal(id, dto.Id);
        Assert.Equal(ESellerApplicationStatus.APPROVED, dto.Status);
        Assert.Equal("Application approved.", dto.Comments);
    }

    [Fact]
    public void SetRevisorUserId_Should_SetReviewedBy()
    {
        var reviewerId = Guid.NewGuid();
        var dto = new RequestSellerVerificationDTO();

        dto.SetRevisorUserId(reviewerId);

        Assert.Equal(reviewerId, dto.ReviewedBy);
    }

    [Fact]
    public void SetRevisorUserId_Should_OverwritePreviousReviewer()
    {
        var firstReviewerId = Guid.NewGuid();
        var secondReviewerId = Guid.NewGuid();

        var dto = new RequestSellerVerificationDTO();

        dto.SetRevisorUserId(firstReviewerId);
        dto.SetRevisorUserId(secondReviewerId);

        Assert.Equal(secondReviewerId, dto.ReviewedBy);
    }

    [Fact]
    public void Serialize_Should_NotIncludeReviewedBy()
    {
        var dto = new RequestSellerVerificationDTO
        {
            Id = Guid.NewGuid(),
            Status = ESellerApplicationStatus.APPROVED,
            Comments = "Application approved."
        };

        dto.SetRevisorUserId(Guid.NewGuid());

        var json = JsonSerializer.Serialize(dto);

        Assert.DoesNotContain("ReviewedBy", json);
        Assert.DoesNotContain("ReviewedBy", json);
    }

    [Fact]
    public void Deserialize_Should_IgnoreReviewedBy()
    {
        var json = """
        {
            "Id": "11111111-1111-1111-1111-111111111111",
            "Status": 2,
            "Comments": "Application approved.",
            "ReviewedBy": "22222222-2222-2222-2222-222222222222"
        }
        """;

        var dto = JsonSerializer.Deserialize<RequestSellerVerificationDTO>(json);

        Assert.NotNull(dto);
        Assert.Equal(Guid.Parse("11111111-1111-1111-1111-111111111111"), dto.Id);
        Assert.Equal(ESellerApplicationStatus.APPROVED, dto.Status);
        Assert.Equal("Application approved.", dto.Comments);
        Assert.Equal(Guid.Empty, dto.ReviewedBy);
    }
}
