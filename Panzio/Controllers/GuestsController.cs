using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Panzio.Data;
using Panzio.DTOs.Guests;
using Panzio.Models;

namespace Panzio.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class GuestsController : ControllerBase
{
    private readonly PanzioContext _context;

    public GuestsController(PanzioContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<GuestDto>>> GetAll(CancellationToken cancellationToken)
    {
        var guests = await _context.Guests
            .AsNoTracking()
            .OrderBy(guest => guest.Name)
            .Select(guest => new GuestDto
            {
                Id = guest.Id,
                Name = guest.Name,
                Email = guest.Email,
                Phone = guest.Phone,
                RegisteredAt = guest.RegisteredAt
            })
            .ToListAsync(cancellationToken);

        return Ok(guests);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<GuestDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var guest = await _context.Guests
            .AsNoTracking()
            .Where(item => item.Id == id)
            .Select(item => new GuestDto
            {
                Id = item.Id,
                Name = item.Name,
                Email = item.Email,
                Phone = item.Phone,
                RegisteredAt = item.RegisteredAt
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (guest is null)
        {
            return NotFound();
        }

        return Ok(guest);
    }

    [HttpPost]
    public async Task<ActionResult<GuestDto>> Create(
        CreateGuestDto request,
        CancellationToken cancellationToken)
    {
        var emailAlreadyExists = await _context.Guests
            .AnyAsync(guest => guest.Email == request.Email, cancellationToken);

        if (emailAlreadyExists)
        {
            return Conflict(new ProblemDetails
            {
                Title = "Ezzel az e-mail-címmel már létezik vendég.",
                Status = StatusCodes.Status409Conflict
            });
        }

        var guest = new Guest
        {
            Name = request.Name,
            Email = request.Email,
            Phone = request.Phone
        };

        _context.Guests.Add(guest);
        await _context.SaveChangesAsync(cancellationToken);

        var response = new GuestDto
        {
            Id = guest.Id,
            Name = guest.Name,
            Email = guest.Email,
            Phone = guest.Phone,
            RegisteredAt = guest.RegisteredAt
        };

        return CreatedAtAction(nameof(GetById), new { id = guest.Id }, response);
    }

    [HttpPatch("{id:int}")]
    public async Task<ActionResult<GuestDto>> Update(
        int id,
        PatchGuestDto request,
        CancellationToken cancellationToken)
    {
        if (request.Name is null && request.Email is null && request.Phone is null && !request.ClearPhone)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Legalább egy módosítandó mezőt meg kell adni.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        var guest = await _context.Guests
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

        if (guest is null)
        {
            return NotFound();
        }

        if (request.Email is not null)
        {
            var emailAlreadyExists = await _context.Guests
                .AnyAsync(item => item.Id != id && item.Email == request.Email, cancellationToken);

            if (emailAlreadyExists)
            {
                return Conflict(new ProblemDetails
                {
                    Title = "Ezzel az e-mail-címmel már létezik vendég.",
                    Status = StatusCodes.Status409Conflict
                });
            }

            guest.Email = request.Email;
        }

        if (request.Name is not null)
        {
            guest.Name = request.Name;
        }

        if (request.Phone is not null)
        {
            guest.Phone = request.Phone;
        }
        else if (request.ClearPhone)
        {
            guest.Phone = null;
        }

        await _context.SaveChangesAsync(cancellationToken);

        return Ok(new GuestDto
        {
            Id = guest.Id,
            Name = guest.Name,
            Email = guest.Email,
            Phone = guest.Phone,
            RegisteredAt = guest.RegisteredAt
        });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var guest = await _context.Guests
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

        if (guest is null)
        {
            return NotFound();
        }

        var hasBookings = await _context.Bookings
            .AnyAsync(booking => booking.GuestId == id, cancellationToken);

        if (hasBookings)
        {
            return Conflict(new ProblemDetails
            {
                Title = "A vendég nem törölhető, mert foglalások tartoznak hozzá.",
                Status = StatusCodes.Status409Conflict
            });
        }

        _context.Guests.Remove(guest);
        await _context.SaveChangesAsync(cancellationToken);

        return NoContent();
    }
}
