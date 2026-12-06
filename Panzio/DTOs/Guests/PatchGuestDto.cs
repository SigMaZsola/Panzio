using System.ComponentModel.DataAnnotations;

namespace Panzio.DTOs.Guests;

public sealed class PatchGuestDto
{
    [StringLength(100, MinimumLength = 1)]
    public string? Name { get; set; }

    [EmailAddress]
    [StringLength(100)]
    public string? Email { get; set; }

    [Phone]
    [StringLength(30)]
    public string? Phone { get; set; }

    public bool ClearPhone { get; set; }
}
