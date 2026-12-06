namespace Panzio.DTOs.Bookings;

public sealed class BookingDto
{
    public int Id { get; set; }

    public int GuestId { get; set; }

    public string GuestName { get; set; } = string.Empty;

    public int RoomId { get; set; }

    public string RoomNumber { get; set; } = string.Empty;

    public DateOnly CheckIn { get; set; }

    public DateOnly CheckOut { get; set; }

    public int NumberOfGuests { get; set; }

    public string Status { get; set; } = string.Empty;

    public decimal TotalPrice { get; set; }

    public DateTime CreatedAt { get; set; }
}
