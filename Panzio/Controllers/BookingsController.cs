using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Panzio.Data;
using Panzio.DTOs.Bookings;
using Panzio.Models;

namespace Panzio.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class BookingsController : ControllerBase
{
    private readonly PanzioContext _context;

    public BookingsController(PanzioContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<BookingDto>>> GetAll(CancellationToken cancellationToken)
    {
        var bookings = await _context.Bookings
            .AsNoTracking()
            .OrderByDescending(booking => booking.CreatedAt)
            .Select(booking => new BookingDto
            {
                Id = booking.Id,
                GuestId = booking.GuestId,
                GuestName = booking.Guest!.Name,
                RoomId = booking.RoomId,
                RoomNumber = booking.Room!.Number,
                CheckIn = booking.CheckIn,
                CheckOut = booking.CheckOut,
                NumberOfGuests = booking.NumberOfGuests,
                Status = booking.Status.ToString(),
                TotalPrice = booking.TotalPrice,
                CreatedAt = booking.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return Ok(bookings);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<BookingDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var booking = await _context.Bookings
            .AsNoTracking()
            .Where(item => item.Id == id)
            .Select(item => new BookingDto
            {
                Id = item.Id,
                GuestId = item.GuestId,
                GuestName = item.Guest!.Name,
                RoomId = item.RoomId,
                RoomNumber = item.Room!.Number,
                CheckIn = item.CheckIn,
                CheckOut = item.CheckOut,
                NumberOfGuests = item.NumberOfGuests,
                Status = item.Status.ToString(),
                TotalPrice = item.TotalPrice,
                CreatedAt = item.CreatedAt
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (booking is null)
        {
            return NotFound();
        }

        return Ok(booking);
    }

    [HttpPost]
    public async Task<ActionResult<BookingDto>> Create(
        CreateBookingDto request,
        CancellationToken cancellationToken)
    {
        var guestExists = await _context.Guests
            .AnyAsync(guest => guest.Id == request.GuestId, cancellationToken);

        if (!guestExists)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "A megadott vendég nem található.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        var room = await _context.Rooms
            .AsNoTracking()
            .Where(item => item.Id == request.RoomId)
            .Select(item => new
            {
                item.Id,
                item.Number,
                item.IsActive,
                Capacity = item.RoomType!.Capacity,
                item.RoomType.PricePerNight
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (room is null)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "A megadott szoba nem található.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        if (!room.IsActive)
        {
            return Conflict(new ProblemDetails
            {
                Title = "Inaktív szoba nem foglalható.",
                Status = StatusCodes.Status409Conflict
            });
        }

        if (request.NumberOfGuests > room.Capacity)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "A vendégek száma meghaladja a szoba kapacitását.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        var checkIn = request.CheckIn!.Value;
        var checkOut = request.CheckOut!.Value;
        var hasConflictingBooking = await _context.Bookings
            .AnyAsync(booking =>
                booking.RoomId == request.RoomId &&
                booking.Status != BookingStatus.Cancelled &&
                booking.CheckIn < checkOut &&
                booking.CheckOut > checkIn,
                cancellationToken);

        if (hasConflictingBooking)
        {
            return Conflict(new ProblemDetails
            {
                Title = "A szoba a megadott időszakban már foglalt.",
                Status = StatusCodes.Status409Conflict
            });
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
        await _context.SaveChangesAsync(cancellationToken);

        var response = await _context.Bookings
            .AsNoTracking()
            .Where(item => item.Id == booking.Id)
            .Select(item => new BookingDto
            {
                Id = item.Id,
                GuestId = item.GuestId,
                GuestName = item.Guest!.Name,
                RoomId = item.RoomId,
                RoomNumber = item.Room!.Number,
                CheckIn = item.CheckIn,
                CheckOut = item.CheckOut,
                NumberOfGuests = item.NumberOfGuests,
                Status = item.Status.ToString(),
                TotalPrice = item.TotalPrice,
                CreatedAt = item.CreatedAt
            })
            .SingleAsync(cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = booking.Id }, response);
    }

    [HttpPatch("{id:int}")]
    public async Task<ActionResult<BookingDto>> UpdateStatus(
        int id,
        PatchBookingDto request,
        CancellationToken cancellationToken)
    {
        if (!Enum.TryParse<BookingStatus>(request.Status, ignoreCase: true, out var newStatus) ||
            !Enum.IsDefined(newStatus))
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Érvénytelen foglalási állapot.",
                Detail = "Érvényes értékek: Pending, Confirmed, CheckedIn, CheckedOut, Cancelled.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        var booking = await _context.Bookings
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

        if (booking is null)
        {
            return NotFound();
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
            return Conflict(new ProblemDetails
            {
                Title = "A foglalás állapota nem módosítható a kért módon.",
                Status = StatusCodes.Status409Conflict
            });
        }

        if (newStatus == BookingStatus.Cancelled && booking.CheckIn <= DateOnly.FromDateTime(DateTime.Today))
        {
            return Conflict(new ProblemDetails
            {
                Title = "A foglalás csak az érkezés napja előtt mondható le.",
                Status = StatusCodes.Status409Conflict
            });
        }

        booking.Status = newStatus;
        await _context.SaveChangesAsync(cancellationToken);

        var response = await _context.Bookings
            .AsNoTracking()
            .Where(item => item.Id == booking.Id)
            .Select(item => new BookingDto
            {
                Id = item.Id,
                GuestId = item.GuestId,
                GuestName = item.Guest!.Name,
                RoomId = item.RoomId,
                RoomNumber = item.Room!.Number,
                CheckIn = item.CheckIn,
                CheckOut = item.CheckOut,
                NumberOfGuests = item.NumberOfGuests,
                Status = item.Status.ToString(),
                TotalPrice = item.TotalPrice,
                CreatedAt = item.CreatedAt
            })
            .SingleAsync(cancellationToken);

        return Ok(response);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var booking = await _context.Bookings
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

        if (booking is null)
        {
            return NotFound();
        }

        if (booking.Status != BookingStatus.Pending ||
            booking.CheckIn <= DateOnly.FromDateTime(DateTime.Today))
        {
            return Conflict(new ProblemDetails
            {
                Title = "Csak érkezés előtt álló, függő foglalás törölhető.",
                Status = StatusCodes.Status409Conflict
            });
        }

        _context.Bookings.Remove(booking);
        await _context.SaveChangesAsync(cancellationToken);

        return NoContent();
    }
}
