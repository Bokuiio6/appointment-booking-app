namespace Mawaeed.Web.Models;

/// <summary>بيانات كارت الموعد الواحد في شبكة المواعيد.</summary>
public record SlotChoice(SlotView Slot, int ServiceId, DateOnly Date, bool IsSelected);
