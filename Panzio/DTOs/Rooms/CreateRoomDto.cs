using System.ComponentModel.DataAnnotations;

namespace Panzio.DTOs.Rooms;

public sealed class CreateRoomDto
{
    [Required]
    [StringLength(10, MinimumLength = 1)]
    public string Number { get; set; } = string.Empty;

    public int Floor { get; set; }

    [Range(1, int.MaxValue)]
    public int RoomTypeId { get; set; }

    public bool IsActive { get; set; } = true;
}
