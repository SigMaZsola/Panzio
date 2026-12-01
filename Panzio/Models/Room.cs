using Microsoft.EntityFrameworkCore;
using Panzio.Models.PanzioFoglalas.Models;
using System.ComponentModel.DataAnnotations;

namespace PanzioFoglalas.Models
{
    [Index(nameof(Number), IsUnique = true)]
    public class Room
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(10)]
        public string Number { get; set; } = string.Empty;

        public int Floor { get; set; }

        public int RoomTypeId { get; set; }
        public RoomType? RoomType { get; set; }

        public bool IsActive { get; set; } = true;

        public List<Booking> Bookings { get; set; } = new();
    }
}