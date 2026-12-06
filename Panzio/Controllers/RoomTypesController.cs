using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Panzio.Data;
using Panzio.DTOs.RoomTypes;
using Panzio.Models.Panzio.Models;

namespace Panzio.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class RoomTypesController : ControllerBase
{
    private readonly PanzioContext _context;

    public RoomTypesController(PanzioContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<RoomTypeDto>>> GetAll(CancellationToken cancellationToken)
    {
        var roomTypes = await _context.RoomTypes
            .AsNoTracking()
            .OrderBy(roomType => roomType.Name)
            .Select(roomType => new RoomTypeDto
            {
                Id = roomType.Id,
                Name = roomType.Name,
                Capacity = roomType.Capacity,
                PricePerNight = roomType.PricePerNight,
                Description = roomType.Description
            })
            .ToListAsync(cancellationToken);

        return Ok(roomTypes);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<RoomTypeDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var roomType = await _context.RoomTypes
            .AsNoTracking()
            .Where(item => item.Id == id)
            .Select(item => new RoomTypeDto
            {
                Id = item.Id,
                Name = item.Name,
                Capacity = item.Capacity,
                PricePerNight = item.PricePerNight,
                Description = item.Description
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (roomType is null)
        {
            return NotFound();
        }

        return Ok(roomType);
    }

    [HttpPost]
    public async Task<ActionResult<RoomTypeDto>> Create(
        CreateRoomTypeDto request,
        CancellationToken cancellationToken)
    {
        var nameAlreadyExists = await _context.RoomTypes
            .AnyAsync(roomType => roomType.Name == request.Name, cancellationToken);

        if (nameAlreadyExists)
        {
            return Conflict(new ProblemDetails
            {
                Title = "A szobatípus neve már létezik.",
                Status = StatusCodes.Status409Conflict
            });
        }

        var roomType = new RoomType
        {
            Name = request.Name,
            Capacity = request.Capacity,
            PricePerNight = request.PricePerNight,
            Description = request.Description
        };

        _context.RoomTypes.Add(roomType);
        await _context.SaveChangesAsync(cancellationToken);

        var response = new RoomTypeDto
        {
            Id = roomType.Id,
            Name = roomType.Name,
            Capacity = roomType.Capacity,
            PricePerNight = roomType.PricePerNight,
            Description = roomType.Description
        };

        return CreatedAtAction(nameof(GetById), new { id = roomType.Id }, response);
    }

    [HttpPatch("{id:int}")]
    public async Task<ActionResult<RoomTypeDto>> Update(
        int id,
        PatchRoomTypeDto request,
        CancellationToken cancellationToken)
    {
        if (request.Name is null && request.Capacity is null && request.PricePerNight is null &&
            request.Description is null && !request.ClearDescription)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Legalább egy módosítandó mezőt meg kell adni.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        var roomType = await _context.RoomTypes
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

        if (roomType is null)
        {
            return NotFound();
        }

        if (request.Name is not null)
        {
            var nameAlreadyExists = await _context.RoomTypes
                .AnyAsync(item => item.Id != id && item.Name == request.Name, cancellationToken);

            if (nameAlreadyExists)
            {
                return Conflict(new ProblemDetails
                {
                    Title = "A szobatípus neve már létezik.",
                    Status = StatusCodes.Status409Conflict
                });
            }

            roomType.Name = request.Name;
        }

        if (request.Capacity.HasValue)
        {
            roomType.Capacity = request.Capacity.Value;
        }

        if (request.PricePerNight.HasValue)
        {
            roomType.PricePerNight = request.PricePerNight.Value;
        }

        if (request.Description is not null)
        {
            roomType.Description = request.Description;
        }
        else if (request.ClearDescription)
        {
            roomType.Description = null;
        }

        await _context.SaveChangesAsync(cancellationToken);

        return Ok(new RoomTypeDto
        {
            Id = roomType.Id,
            Name = roomType.Name,
            Capacity = roomType.Capacity,
            PricePerNight = roomType.PricePerNight,
            Description = roomType.Description
        });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var roomType = await _context.RoomTypes
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

        if (roomType is null)
        {
            return NotFound();
        }

        var hasRooms = await _context.Rooms
            .AnyAsync(room => room.RoomTypeId == id, cancellationToken);

        if (hasRooms)
        {
            return Conflict(new ProblemDetails
            {
                Title = "A szobatípus nem törölhető, mert szobák tartoznak hozzá.",
                Status = StatusCodes.Status409Conflict
            });
        }

        _context.RoomTypes.Remove(roomType);
        await _context.SaveChangesAsync(cancellationToken);

        return NoContent();
    }
}
