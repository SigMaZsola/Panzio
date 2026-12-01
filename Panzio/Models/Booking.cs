using Panzio.Models;
using System.ComponentModel.DataAnnotations;

namespace PanzioFoglalas.Models
{
    public class Booking : IValidatableObject
    {
        public int Id { get; set; }

        public int GuestId { get; set; }
        public Guest? Guest { get; set; }

        public int RoomId { get; set; }
        public Room? Room { get; set; }

        public DateOnly CheckIn { get; set; }
        public DateOnly CheckOut { get; set; }

        [Range(1, int.MaxValue)]
        public int NumberOfGuests { get; set; }

        public BookingStatus Status { get; set; } = BookingStatus.Pending;

        [Range(0, double.MaxValue)]
        public decimal TotalPrice { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public Review? Review { get; set; }


        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (CheckOut <= CheckIn)
            {
                yield return new ValidationResult(
                    "A távozás napjának az érkezés napjánál későbbinek kell lennie.",
                    new[] { nameof(CheckOut) });
            }
        }
    }
}