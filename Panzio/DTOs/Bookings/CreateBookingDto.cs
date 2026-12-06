using System.ComponentModel.DataAnnotations;

namespace Panzio.DTOs.Bookings;

public sealed class CreateBookingDto : IValidatableObject
{
    [Range(1, int.MaxValue)]
    public int GuestId { get; set; }

    [Range(1, int.MaxValue)]
    public int RoomId { get; set; }

    [Required]
    public DateOnly? CheckIn { get; set; }

    [Required]
    public DateOnly? CheckOut { get; set; }

    [Range(1, int.MaxValue)]
    public int NumberOfGuests { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (CheckIn.HasValue && CheckOut.HasValue && CheckOut.Value <= CheckIn.Value)
        {
            yield return new ValidationResult(
                "A távozás napjának az érkezés napjánál későbbinek kell lennie.",
                new[] { nameof(CheckOut) });
        }
    }
}
