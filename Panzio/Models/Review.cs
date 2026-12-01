using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace PanzioFoglalas.Models
{
    [Index(nameof(BookingId), IsUnique = true)]
    public class Review
    {
        public int Id { get; set; }

        public int BookingId { get; set; }
        public Booking? Booking { get; set; }

        [Range(1, 5)]
        public int Rating { get; set; }

        [MaxLength(1000)]
        public string? Comment { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}