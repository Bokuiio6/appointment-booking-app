namespace Mawaeed.Web.Models;

/// <summary>الطلب اللي بيوصل من الفورم بعد ما يتأكد منه السيرفر.</summary>
public record BookingRequest(
    int ServiceId,
    DateOnly Date,
    TimeOnly Slot,
    string CustomerName,
    string CustomerPhone,
    string? CustomerEmail,
    string? Notes);

public enum BookingOutcome
{
    Created,
    ServiceNotFound,
    SlotInvalid,
    SlotTaken,
    ValidationFailed
}

public record BookingResult(BookingOutcome Outcome, Booking? Booking, string? Error)
{
    public bool Succeeded => Outcome == BookingOutcome.Created;

    public static BookingResult Ok(Booking booking) => new(BookingOutcome.Created, booking, null);

    public static BookingResult Fail(BookingOutcome outcome, string error) => new(outcome, null, error);
}
