using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Panzio.Data;
using Panzio.DTOs.Rooms;
using Panzio.DTOs.Result;
using Panzio.Models;

namespace Panzio.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class RoomsController : ControllerBase
{
    private readonly PanzioContext _context;

    public RoomsController(PanzioContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<PageResultDto<RoomDto>>> GetAll(
        DateOnly? checkIn,
        DateOnly? checkOut,
        int? capacity,
        int page = 1,
        int pageSize = 10,
        string sortBy = "Number",
        bool descending = false,
        CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize < 1 || pageSize > 100)
        {
            return BadRequest("Hibás lapozási paraméter.");
        }

        var hasSearchParameters = checkIn.HasValue || checkOut.HasValue || capacity.HasValue;
        if (hasSearchParameters &&
            (!checkIn.HasValue || !checkOut.HasValue || !capacity.HasValue))
        {
            return BadRequest("A checkIn, checkOut és capacity paraméterek együtt szükségesek.");
        }

        if (checkIn.HasValue && checkOut.HasValue && checkIn.Value >= checkOut.Value)
        {
            return BadRequest("Hibás időszak.");
        }

        if (capacity is < 1)
        {
            return BadRequest("A kapacitás legalább 1 legyen.");
        }

        IQueryable<Room> query = _context.Rooms.AsNoTracking();

        if (hasSearchParameters)
        {
            query = query.Where(room =>
                room.IsActive &&
                room.RoomType!.Capacity >= capacity!.Value &&
                !room.Bookings.Any(booking =>
                    booking.Status != BookingStatus.Cancelled &&
                    booking.CheckIn < checkOut!.Value &&
                    booking.CheckOut > checkIn!.Value));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        query = sortBy.ToLowerInvariant() switch
        {
            "floor" => descending
                ? query.OrderByDescending(room => room.Floor).ThenBy(room => room.Id)
                : query.OrderBy(room => room.Floor).ThenBy(room => room.Id),
            "roomtype" => descending
                ? query.OrderByDescending(room => room.RoomType!.Name).ThenBy(room => room.Id)
                : query.OrderBy(room => room.RoomType!.Name).ThenBy(room => room.Id),
            _ => descending
                ? query.OrderByDescending(room => room.Number).ThenBy(room => room.Id)
                : query.OrderBy(room => room.Number).ThenBy(room => room.Id)
        };

        var rooms = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(room => new RoomDto
            {
                Id = room.Id,
                Number = room.Number,
                Floor = room.Floor,
                RoomTypeId = room.RoomTypeId,
                RoomTypeName = room.RoomType!.Name,
                IsActive = room.IsActive
            })
            .ToListAsync(cancellationToken);

        return Ok(new PageResultDto<RoomDto>
        {
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize,
            Items = rooms
        });
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<RoomDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var room = await _context.Rooms
            .AsNoTracking()
            .Where(item => item.Id == id)
            .Select(item => new RoomDto
            {
                Id = item.Id,
                Number = item.Number,
                Floor = item.Floor,
                RoomTypeId = item.RoomTypeId,
                RoomTypeName = item.RoomType!.Name,
                IsActive = item.IsActive
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (room is null)
        {
            return NotFound();
        }

        return Ok(room);
    }

    [HttpPost]
    public async Task<ActionResult<RoomDto>> Create(
        CreateRoomDto request,
        CancellationToken cancellationToken)
    {
        var numberAlreadyExists = await _context.Rooms
            .AnyAsync(room => room.Number == request.Number, cancellationToken);

        if (numberAlreadyExists)
        {
            return Conflict(new ProblemDetails
            {
                Title = "Ilyen szobaszám már létezik.",
                Status = StatusCodes.Status409Conflict
            });
        }

        var roomTypeExists = await _context.RoomTypes
            .AnyAsync(roomType => roomType.Id == request.RoomTypeId, cancellationToken);

        if (!roomTypeExists)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "A megadott szobatípus nem található.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        var room = new Room
        {
            Number = request.Number,
            Floor = request.Floor,
            RoomTypeId = request.RoomTypeId,
            IsActive = request.IsActive
        };

        _context.Rooms.Add(room);
        await _context.SaveChangesAsync(cancellationToken);

        var response = await _context.Rooms
            .AsNoTracking()
            .Where(item => item.Id == room.Id)
            .Select(item => new RoomDto
            {
                Id = item.Id,
                Number = item.Number,
                Floor = item.Floor,
                RoomTypeId = item.RoomTypeId,
                RoomTypeName = item.RoomType!.Name,
                IsActive = item.IsActive
            })
            .SingleAsync(cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = room.Id }, response);
    }

    [HttpPatch("{id:int}")]
    public async Task<ActionResult<RoomDto>> Update(
        int id,
        PatchRoomDto request,
        CancellationToken cancellationToken)
    {
        if (request.Number is null && request.Floor is null && request.RoomTypeId is null && request.IsActive is null)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Legalább egy módosítandó mezőt meg kell adni.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        var room = await _context.Rooms
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

        if (room is null)
        {
            return NotFound();
        }

        if (request.Number is not null)
        {
            var numberAlreadyExists = await _context.Rooms
                .AnyAsync(item => item.Id != id && item.Number == request.Number, cancellationToken);

            if (numberAlreadyExists)
            {
                return Conflict(new ProblemDetails
                {
                    Title = "Ilyen szobaszám már létezik.",
                    Status = StatusCodes.Status409Conflict
                });
            }

            room.Number = request.Number;
        }

        if (request.RoomTypeId.HasValue)
        {
            var roomTypeExists = await _context.RoomTypes
                .AnyAsync(roomType => roomType.Id == request.RoomTypeId.Value, cancellationToken);

            if (!roomTypeExists)
            {
                return BadRequest(new ProblemDetails
                {
                    Title = "A megadott szobatípus nem található.",
                    Status = StatusCodes.Status400BadRequest
                });
            }

            room.RoomTypeId = request.RoomTypeId.Value;
        }

        if (request.Floor.HasValue)
        {
            room.Floor = request.Floor.Value;
        }

        if (request.IsActive.HasValue)
        {
            room.IsActive = request.IsActive.Value;
        }

        await _context.SaveChangesAsync(cancellationToken);

        var response = await _context.Rooms
            .AsNoTracking()
            .Where(item => item.Id == room.Id)
            .Select(item => new RoomDto
            {
                Id = item.Id,
                Number = item.Number,
                Floor = item.Floor,
                RoomTypeId = item.RoomTypeId,
                RoomTypeName = item.RoomType!.Name,
                IsActive = item.IsActive
            })
            .SingleAsync(cancellationToken);

        return Ok(response);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var room = await _context.Rooms
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

        if (room is null)
        {
            return NotFound();
        }

        var hasBookings = await _context.Bookings
            .AnyAsync(booking => booking.RoomId == id, cancellationToken);

        if (hasBookings)
        {
            return Conflict(new ProblemDetails
            {
                Title = "A szoba nem törölhető, mert foglalások tartoznak hozzá.",
                Status = StatusCodes.Status409Conflict
            });
        }

        _context.Rooms.Remove(room);
        await _context.SaveChangesAsync(cancellationToken);

        return NoContent();
    }


    //Keresés
    [HttpGet("search")]
    public async Task<IActionResult> SearchRooms(
    DateOnly checkIn,
    DateOnly checkOut,
    int capacity)
    {
        if (checkIn >= checkOut)
            return BadRequest("Hibás időszak.");

        if (capacity < 1)
            return BadRequest("A férőhely legalább 1 legyen.");

        var rooms = await _context.Rooms
            .Where(r =>
                r.IsActive &&
                r.RoomType!.Capacity >= capacity &&
                !r.Bookings.Any(b =>
                    b.Status != BookingStatus.Cancelled &&
                    b.CheckIn < checkOut &&
                    b.CheckOut > checkIn
                )
            )
            .Select(r => new
            {
                r.Id,
                r.Number,
                r.Floor,
                Capacity = r.RoomType!.Capacity,
                RoomType = r.RoomType.Name,
                PricePerNight = r.RoomType.PricePerNight
            })
            .ToListAsync();

        return Ok(rooms);
    }

    
}
