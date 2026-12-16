using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Panzio.Data;
using Panzio.DTOs.Bookings;
using Panzio.DTOs.Result;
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
    public async Task<ActionResult<PageResultDto<BookingDto>>> GetAll(
        DateOnly? from,
        DateOnly? to,
        string? status,
        int? guestId,
        int page = 1,
        int pageSize = 10,
        string sortBy = "CreatedAt",
        bool descending = true,
        CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize < 1 || pageSize > 100)
        {
            return BadRequest("Hibás lapozási paraméter.");
        }

        if (from.HasValue && to.HasValue && from.Value >= to.Value)
        {
            return BadRequest("Hibás időszak.");
        }

        IQueryable<Booking> query = _context.Bookings.AsNoTracking();

        if (from.HasValue)
        {
            query = query.Where(booking => booking.CheckOut > from.Value);
        }

        if (to.HasValue)
        {
            query = query.Where(booking => booking.CheckIn < to.Value);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<BookingStatus>(status, true, out var bookingStatus))
            {
                return BadRequest("Ismeretlen foglalási állapot.");
            }

            query = query.Where(booking => booking.Status == bookingStatus);
        }

        if (guestId.HasValue)
        {
            query = query.Where(booking => booking.GuestId == guestId.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        query = sortBy.ToLowerInvariant() switch
        {
            "checkin" => descending
                ? query.OrderByDescending(booking => booking.CheckIn).ThenBy(booking => booking.Id)
                : query.OrderBy(booking => booking.CheckIn).ThenBy(booking => booking.Id),
            "checkout" => descending
                ? query.OrderByDescending(booking => booking.CheckOut).ThenBy(booking => booking.Id)
                : query.OrderBy(booking => booking.CheckOut).ThenBy(booking => booking.Id),
            "totalprice" => descending
                ? query.OrderByDescending(booking => booking.TotalPrice).ThenBy(booking => booking.Id)
                : query.OrderBy(booking => booking.TotalPrice).ThenBy(booking => booking.Id),
            _ => descending
                ? query.OrderByDescending(booking => booking.CreatedAt).ThenBy(booking => booking.Id)
                : query.OrderBy(booking => booking.CreatedAt).ThenBy(booking => booking.Id)
        };

        var bookings = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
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

        return Ok(new PageResultDto<BookingDto>
        {
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize,
            Items = bookings
        });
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
    [HttpGet("filter")]
    public async Task<IActionResult> FilterBookings(
    DateOnly? from,
    DateOnly? to,
    string? status,
    int? guestId,
    int page = 1,
    int pageSize = 10,
    string sortBy = "CheckIn",
    bool descending = false)
    {
        if (page < 1 || pageSize < 1 || pageSize > 100)
            return BadRequest("Hibás lapozási paraméter.");

        if (from.HasValue && to.HasValue && from >= to)
            return BadRequest("Hibás időszak.");


        var query = _context.Bookings.AsNoTracking().AsQueryable();

        if (from.HasValue)
        {
            query = query.Where(b => b.CheckOut > from.Value);
        }

        if (to.HasValue)
        {
            query = query.Where(b => b.CheckIn < to.Value);
        }

        if (!string.IsNullOrEmpty(status))
        {
            query = query.Where(b => b.Status.ToString() == status);
        }


        if (guestId.HasValue)
        {
            query = query.Where(b => b.GuestId == guestId.Value);
        }

        int totalCount = await query.CountAsync();


        query = sortBy.ToLower() switch
        {
            "checkin" => descending
                ? query.OrderByDescending(b => b.CheckIn)
                : query.OrderBy(b => b.CheckIn),

            "checkout" => descending
                ? query.OrderByDescending(b => b.CheckOut)
                : query.OrderBy(b => b.CheckOut),

            "totalprice" => descending
                ? query.OrderByDescending(b => b.TotalPrice)
                : query.OrderBy(b => b.TotalPrice),

            "createdat" => descending
                ? query.OrderByDescending(b => b.CreatedAt)
                : query.OrderBy(b => b.CreatedAt),

            _ => query.OrderBy(b => b.Id)
        };


        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(b => new
            {
                b.Id,
                b.GuestId,
                GuestName = b.Guest!.Name,
                b.RoomId,
                RoomNumber = b.Room!.Number,
                b.CheckIn,
                b.CheckOut,
                b.NumberOfGuests,
                Status = b.Status.ToString(),
                b.TotalPrice,
                b.CreatedAt
            })
            .ToListAsync();

        return Ok(new
        {
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize,
            TotalPages = (int)Math.Ceiling(
                totalCount / (double)pageSize),
            Items = items
        });
    }

}
