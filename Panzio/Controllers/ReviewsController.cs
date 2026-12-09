
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Panzio.Data;
using Panzio.DTOs;
using Panzio.DTOs.Review;
using Panzio.Models;

namespace Panzio.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ReviewsController : ControllerBase
    {
        private readonly PanzioContext _context;

        public ReviewsController(PanzioContext context)
        {
            _context = context;
        }

        // GET: api/Reviews
        [HttpGet]
        public async Task<ActionResult<IEnumerable<ReviewDto>>> GetReviews()
        {
            var reviews = await _context.Reviews
                .AsNoTracking()
                .Select(r => new ReviewDto
                {
                    Id = r.Id,
                    BookingId = r.BookingId,
                    Rating = r.Rating,
                    Comment = r.Comment,
                    CreatedAt = r.CreatedAt
                })
                .ToListAsync();

            return Ok(reviews);
        }

        // GET: api/Reviews/5
        [HttpGet("{id}")]
        public async Task<ActionResult<ReviewDto>> GetReview(int id)
        {
            var review = await _context.Reviews
                .AsNoTracking()
                .Where(r => r.Id == id)
                .Select(r => new ReviewDto
                {
                    Id = r.Id,
                    BookingId = r.BookingId,
                    Rating = r.Rating,
                    Comment = r.Comment,
                    CreatedAt = r.CreatedAt
                })
                .FirstOrDefaultAsync();

            if (review == null)
                return NotFound("Az értékelés nem található.");

            return Ok(review);
        }

        // POST: api/Reviews
        [HttpPost]
        public async Task<ActionResult<ReviewDto>> CreateReview(
            CreateReviewDto dto)
        {
            // Foglalás ellenőrzése
            var booking = await _context.Bookings
                .FirstOrDefaultAsync(b => b.Id == dto.BookingId);

            if (booking == null)
                return NotFound("A foglalás nem található.");

            // Egy foglaláshoz csak egy értékelés tartozhat
            bool alreadyReviewed = await _context.Reviews
                .AnyAsync(r => r.BookingId == dto.BookingId);

            if (alreadyReviewed)
                return Conflict("Ehhez a foglaláshoz már tartozik értékelés.");

            // Csak kijelentkezett foglalás értékelhető.
            // A státusz szövegét igazítsd a saját Booking modelledhez!
            if (booking.Status.ToString() != "Kijelentkezett")
                return BadRequest("Csak lezárult foglalás értékelhető.");

            var review = new Review
            {
                BookingId = dto.BookingId,
                Rating = dto.Rating,
                Comment = dto.Comment,
                CreatedAt = DateTime.Now
            };

            _context.Reviews.Add(review);
            await _context.SaveChangesAsync();

            var response = new ReviewDto
            {
                Id = review.Id,
                BookingId = review.BookingId,
                Rating = review.Rating,
                Comment = review.Comment,
                CreatedAt = review.CreatedAt
            };

            return CreatedAtAction(
                nameof(GetReview),
                new { id = review.Id },
                response
            );
        }
    }
}
