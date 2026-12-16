using Microsoft.EntityFrameworkCore;
using Panzio.Data;
using Panzio.DTOs.Bookings;
using Panzio.Models;

namespace Panzio.Services;

public sealed class BookingService
{
    private readonly PanzioContext _context;

    public BookingService(PanzioContext context)
    {
        _context = context;
    }

    public async Task<Booking> CreateAsync(CreateBookingDto request, CancellationToken cancellationToken)
    {
        var guestExists = await _context.Guests.AnyAsync(
            guest => guest.Id == request.GuestId, cancellationToken);
        if (!guestExists)
        {
            throw new BusinessRuleException("A megadott vendég nem található.", StatusCodes.Status404NotFound);
        }

        var room = await _context.Rooms
            .AsNoTracking()
            .Where(item => item.Id == request.RoomId)
            .Select(item => new
            {
                item.IsActive,
                Capacity = item.RoomType!.Capacity,
                item.RoomType.PricePerNight
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (room is null)
        {
            throw new BusinessRuleException("A megadott szoba nem található.", StatusCodes.Status404NotFound);
        }

        if (!room.IsActive)
        {
            throw new BusinessRuleException("Inaktív szoba nem foglalható.", StatusCodes.Status409Conflict);
        }

        var checkIn = request.CheckIn!.Value;
        var checkOut = request.CheckOut!.Value;
        if (request.NumberOfGuests > room.Capacity)
        {
            throw new BusinessRuleException(
                "A vendégek száma meghaladja a szoba kapacitását.", StatusCodes.Status422UnprocessableEntity);
        }

        await using var transaction = await _context.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, cancellationToken);

        var hasConflictingBooking = await _context.Bookings.AnyAsync(
            booking => booking.RoomId == request.RoomId &&
                       booking.Status != BookingStatus.Cancelled &&
                       booking.CheckIn < checkOut &&
                       booking.CheckOut > checkIn,
            cancellationToken);

        if (hasConflictingBooking)
        {
            throw new BusinessRuleException(
                "A szoba a megadott időszakban már foglalt.", StatusCodes.Status409Conflict);
        }

        var booking = new Booking
        {
            GuestId = request.GuestId,
            RoomId = request.RoomId,
            CheckIn = checkIn,
            CheckOut = checkOut,
            NumberOfGuests = request.NumberOfGuests,
            Status = BookingStatus.Pending,
            TotalPrice = (checkOut.DayNumber - checkIn.DayNumber) * room.PricePerNight
        };

        _context.Bookings.Add(booking);
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
        {
            await transaction.RollbackAsync(cancellationToken);
            throw new BusinessRuleException(
                "A foglalás ütközik egy másik, párhuzamosan rögzített foglalással.",
                StatusCodes.Status409Conflict) { Source = exception.Source };
        }

        return booking;
    }

    public async Task<Booking> ChangeStatusAsync(
        int id,
        string requestedStatus,
        CancellationToken cancellationToken)
    {
        if (!Enum.TryParse<BookingStatus>(requestedStatus, true, out var newStatus) ||
            !Enum.IsDefined(newStatus))
        {
            throw new BusinessRuleException(
                "Érvénytelen foglalási állapot. Érvényes értékek: Pending, Confirmed, CheckedIn, CheckedOut, Cancelled.",
                StatusCodes.Status400BadRequest);
        }

        var booking = await _context.Bookings
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (booking is null)
        {
            throw new BusinessRuleException("A foglalás nem található.", StatusCodes.Status404NotFound);
        }

        var canChangeStatus = booking.Status switch
        {
            BookingStatus.Pending => newStatus is BookingStatus.Confirmed or BookingStatus.Cancelled,
            BookingStatus.Confirmed => newStatus is BookingStatus.CheckedIn or BookingStatus.Cancelled,
            BookingStatus.CheckedIn => newStatus == BookingStatus.CheckedOut,
            _ => false
        };

        if (!canChangeStatus)
        {
            throw new BusinessRuleException(
                "A foglalás állapota nem módosítható a kért módon.", StatusCodes.Status409Conflict);
        }

        if (newStatus == BookingStatus.Cancelled &&
            booking.CheckIn <= DateOnly.FromDateTime(DateTime.Today))
        {
            throw new BusinessRuleException(
                "A foglalás csak az érkezés napja előtt mondható le.", StatusCodes.Status409Conflict);
        }

        booking.Status = newStatus;
        await _context.SaveChangesAsync(cancellationToken);
        return booking;
    }
}
