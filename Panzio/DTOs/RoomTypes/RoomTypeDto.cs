namespace Panzio.DTOs.RoomTypes;

public sealed class RoomTypeDto
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public int Capacity { get; set; }

    public decimal PricePerNight { get; set; }

    public string? Description { get; set; }
}
