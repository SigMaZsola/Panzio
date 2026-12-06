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
}
