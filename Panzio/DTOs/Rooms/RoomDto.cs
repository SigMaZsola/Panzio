namespace Panzio.DTOs.Rooms;

public sealed class RoomDto
{
    public int Id { get; set; }

    public string Number { get; set; } = string.Empty;

    public int Floor { get; set; }

    public int RoomTypeId { get; set; }

    public string RoomTypeName { get; set; } = string.Empty;

    public bool IsActive { get; set; }
}
