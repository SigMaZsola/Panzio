using System.ComponentModel.DataAnnotations;

namespace Panzio.DTOs.Review
{
    public class CreateReviewDto
    {

            [Required]
            public int BookingId { get; set; }

            [Range(1, 5)]
            public int Rating { get; set; }

            [MaxLength(1000)]
            public string? Comment { get; set; }
        }
    }
