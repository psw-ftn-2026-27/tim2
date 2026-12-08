namespace Payment.Application.Discounts;

// Discount days are calendar days in UTC, like every timestamp in the backend (DateTime.UtcNow
// throughout). Near local midnight this differs from the owner's wall clock; the team accepts
// that until a time-zone decision is made for the whole platform.
public static class DiscountCalendar
{
    public static DateOnly Today()
    {
        return DateOnly.FromDateTime(DateTime.UtcNow);
    }
}
