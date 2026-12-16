using Microsoft.EntityFrameworkCore;
using Panzio.Data;
using Panzio.DTOs.Review;
using Panzio.Models;

namespace Panzio.Services;

public sealed class ReviewService
{
    private readonly PanzioContext _context;

    public ReviewService(PanzioContext context)
    {
        _context = context;
    }

    public async Task<Review> CreateAsync(CreateReviewDto request, CancellationToken cancellationToken)
    {
        var booking = await _context.Bookings
            .FirstOrDefaultAsync(item => item.Id == request.BookingId, cancellationToken);
        if (booking is null)
        {
            throw new BusinessRuleException("A foglalás nem található.", StatusCodes.Status404NotFound);
        }

        if (booking.Status != BookingStatus.CheckedOut)
        {
            throw new BusinessRuleException(
                "Csak lezárult foglalás értékelhető.", StatusCodes.Status409Conflict);
        }

        if (await _context.Reviews.AnyAsync(
                review => review.BookingId == request.BookingId, cancellationToken))
        {
            throw new BusinessRuleException(
                "Ehhez a foglaláshoz már tartozik értékelés.", StatusCodes.Status409Conflict);
        }

        var review = new Review
        {
            BookingId = request.BookingId,
            Rating = request.Rating,
            Comment = request.Comment
        };

        _context.Reviews.Add(review);
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            throw new BusinessRuleException(
                "Ehhez a foglaláshoz már tartozik értékelés.", StatusCodes.Status409Conflict);
        }

        return review;
    }
}
