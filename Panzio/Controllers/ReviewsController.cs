
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Panzio.Data;
using Panzio.DTOs;
using Panzio.DTOs.Review;
using Panzio.Models;
using Panzio.Services;

namespace Panzio.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ReviewsController : ControllerBase
    {
        private readonly PanzioContext _context;
        private readonly ReviewService _reviewService;

        public ReviewsController(PanzioContext context, ReviewService reviewService)
        {
            _context = context;
            _reviewService = reviewService;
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
            CreateReviewDto dto,
            CancellationToken cancellationToken)
        {
            Review review;
            try
            {
                review = await _reviewService.CreateAsync(dto, cancellationToken);
            }
            catch (BusinessRuleException exception)
            {
                return StatusCode(exception.StatusCode, new ProblemDetails
                {
                    Title = exception.Message,
                    Status = exception.StatusCode
                });
            }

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

        [HttpPatch("{id:int}")]
        public async Task<ActionResult<ReviewDto>> UpdateReview(
            int id,
            PatchReviewDto request,
            CancellationToken cancellationToken)
        {
            if (request.Rating is null && request.Comment is null)
            {
                return BadRequest(new ProblemDetails
                {
                    Title = "Legalább egy módosítandó mezőt meg kell adni.",
                    Status = StatusCodes.Status400BadRequest
                });
            }

            var review = await _context.Reviews
                .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

            if (review is null)
            {
                return NotFound("Az értékelés nem található.");
            }

            if (request.Rating.HasValue)
            {
                review.Rating = request.Rating.Value;
            }

            if (request.Comment is not null)
            {
                review.Comment = request.Comment;
            }

            await _context.SaveChangesAsync(cancellationToken);

            return Ok(new ReviewDto
            {
                Id = review.Id,
                BookingId = review.BookingId,
                Rating = review.Rating,
                Comment = review.Comment,
                CreatedAt = review.CreatedAt
            });
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteReview(
            int id,
            CancellationToken cancellationToken)
        {
            var review = await _context.Reviews
                .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

            if (review is null)
            {
                return NotFound("Az értékelés nem található.");
            }

            _context.Reviews.Remove(review);
            await _context.SaveChangesAsync(cancellationToken);

            return NoContent();
        }
    }
}
