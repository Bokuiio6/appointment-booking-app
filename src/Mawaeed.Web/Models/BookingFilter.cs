namespace Mawaeed.Web.Models;

public class BookingFilter
{
    public DateOnly? Date { get; set; }
    public BookingStatus? Status { get; set; }
    public int? ServiceId { get; set; }
    public string? Query { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 12;

    public bool HasAnyFilter => Date.HasValue || Status.HasValue || ServiceId.HasValue
                                || !string.IsNullOrWhiteSpace(Query);
}

public record PagedResult<T>(IReadOnlyList<T> Items, int TotalCount, int Page, int PageSize)
{
    public int TotalPages => PageSize <= 0 ? 1 : (int)Math.Ceiling(TotalCount / (double)PageSize);
    public bool HasPrevious => Page > 1;
    public bool HasNext => Page < TotalPages;
}
