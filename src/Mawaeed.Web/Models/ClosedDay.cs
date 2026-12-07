namespace Mawaeed.Web.Models;

/// <summary>يوم مغلق استثنائيًا (عطلة أو إجازة).</summary>
public class ClosedDay
{
    public int Id { get; set; }

    public DateOnly Date { get; set; }

    public string Reason { get; set; } = string.Empty;
}
