using FinOpsCore.Application.DTOs;
using FinOpsCore.Domain.Entities;
using FinOpsCore.Domain.Enums;

namespace FinOpsCore.UnitTests;

public sealed class PaginationAndDismissTests
{
    private static OptimizationRecommendation NewRec() => new()
    {
        Provider = "AWS",
        ResourceId = "r-1",
        ResourceName = "vm",
        ResourceType = "VM",
        Title = "t",
        Rationale = "r"
    };

    [Fact]
    public void Dismiss_SetsStatusAndAuditFields()
    {
        var rec = NewRec();
        rec.Dismiss("  alice  ");

        Assert.Equal(RecommendationStatus.Dismissed, rec.Status);
        Assert.Equal("alice", rec.AppliedBy);
        Assert.NotNull(rec.AppliedAtUtc);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Dismiss_BlankUser_Throws(string user)
    {
        var rec = NewRec();
        Assert.Throws<ArgumentException>(() => rec.Dismiss(user));
        Assert.Equal(RecommendationStatus.Pending, rec.Status);
    }

    [Fact]
    public void PagedResult_ExposesValues()
    {
        var r = new PagedResult<int>([1, 2, 3], 2, 3, 7, 3);

        Assert.Equal(3, r.Items.Count);
        Assert.Equal(2, r.Page);
        Assert.Equal(3, r.PageSize);
        Assert.Equal(7, r.TotalCount);
        Assert.Equal(3, r.TotalPages);
    }

    [Fact]
    public void DismissRequest_AllowsNullReason()
    {
        var req = new DismissRecommendationRequest("bob", null);
        Assert.Equal("bob", req.DismissedBy);
        Assert.Null(req.Reason);
    }
}
