using System.ComponentModel.DataAnnotations;

namespace Panzio.DTOs.Bookings;

public sealed class PatchBookingDto
{
    [Required]
    public string Status { get; set; } = string.Empty;
}
