using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Panzio.Data;
using Panzio.DTOs.Rooms;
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
    public async Task<ActionResult<IEnumerable<RoomDto>>> GetAll(CancellationToken cancellationToken)
    {
        var rooms = await _context.Rooms
            .AsNoTracking()
            .OrderBy(room => room.Number)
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

        return Ok(rooms);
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
}
