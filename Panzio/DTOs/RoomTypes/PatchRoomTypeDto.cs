using System.ComponentModel.DataAnnotations;

namespace Panzio.DTOs.RoomTypes;

public sealed class PatchRoomTypeDto
{
    [StringLength(50, MinimumLength = 1)]
    public string? Name { get; set; }

    [Range(1, 10)]
    public int? Capacity { get; set; }

    [Range(typeof(decimal), "0.01", "79228162514264337593543950335", ParseLimitsInInvariantCulture = true)]
    public decimal? PricePerNight { get; set; }

    public string? Description { get; set; }

    public bool ClearDescription { get; set; }
}
