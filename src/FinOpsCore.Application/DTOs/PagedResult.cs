namespace FinOpsCore.Application.DTOs;

public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages);

public sealed record DismissRecommendationRequest(string DismissedBy, string? Reason);
