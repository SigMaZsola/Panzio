using Microsoft.EntityFrameworkCore;

namespace Panzio.Models
{
    using System.ComponentModel.DataAnnotations;
    using Microsoft.EntityFrameworkCore;

    namespace PanzioFoglalas.Models
    {
        [Index(nameof(Name), IsUnique = true)]   // egyedi név
        public class RoomType
        {
            public int Id { get; set; }

            [Required]
            [MaxLength(50)]
            public string Name { get; set; } = string.Empty;

            [Required]
            [Range(1, 10)]
            public int Capacity { get; set; }

            [Required]
            [Range(0.01, double.MaxValue)]
            public decimal PricePerNight { get; set; }

            public string? Description { get; set; }

            public List<Room> Rooms { get; set; } = new();
        }
    }
}
