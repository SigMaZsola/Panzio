using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace PanzioFoglalas.Models
{
    [Index(nameof(Email), IsUnique = true)]
    public class Guest
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [MaxLength(100)]
        public string Email { get; set; } = string.Empty;

        [Phone]
        [MaxLength(30)]
        public string? Phone { get; set; }

        public DateTime RegisteredAt { get; set; } = DateTime.Now;

        public List<Booking> Bookings { get; set; } = new();
    }
}