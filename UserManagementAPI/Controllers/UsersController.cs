using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UserManagementAPI.Data;
using UserManagementAPI.DTOs;
using UserManagementAPI.Models;

namespace UserManagementAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UsersController(UserDbContext db, ILogger<UsersController> logger) : ControllerBase
{
    // GET: /api/users
    // Optional search + pagination to reduce payload size and improve performance
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<UserReadDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<UserReadDto>>> GetUsers(
        [FromQuery] string? search = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken ct = default)
    {
        pageNumber = pageNumber < 1 ? 1 : pageNumber;
        pageSize = pageSize is < 1 or > 200 ? 50 : pageSize; // cap to avoid huge responses

        IQueryable<User> query = db.Users.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.ToLowerInvariant();
            query = query.Where(u =>
                u.FirstName.ToLower().Contains(term) ||
                u.LastName.ToLower().Contains(term) ||
                u.Email.ToLower().Contains(term) ||
                (u.Department != null && u.Department.ToLower().Contains(term)));
        }

        var totalCount = await query.CountAsync(ct);

        var users = await query
            .OrderBy(u => u.LastName).ThenBy(u => u.FirstName)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        var userDtos = users.Select(ToReadDto).ToList();

        Response.Headers["X-Total-Count"] = totalCount.ToString();
        Response.Headers["X-Page-Number"] = pageNumber.ToString();
        Response.Headers["X-Page-Size"] = pageSize.ToString();

        return Ok(users);
    }

    // GET: /api/users/{id}
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(UserReadDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserReadDto>> GetUserById(Guid id, CancellationToken ct = default)
    {
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id, ct);
        if (user is null)
        {
            logger.LogInformation("User not found. Id={UserId}", id);
            return NotFound();
        }
        return Ok(ToReadDto(user));
    }

    // POST: /api/users
    [HttpPost]
    [ProducesResponseType(typeof(UserReadDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<UserReadDto>> CreateUser([FromBody] UserCreateDto dto, CancellationToken ct)
    {
        // [ApiController] + DataAnnotations handle most validation, we just add business checks.
        var exists = await db.Users.AnyAsync(u => u.Email == dto.Email, ct);
        if (exists)
        {
            ModelState.AddModelError(nameof(dto.Email), "Email is already in use.");
            return ValidationProblem(ModelState);
        }

        var user = new User
        {
            FirstName = dto.FirstName.Trim(),
            LastName = dto.LastName.Trim(),
            Email = dto.Email.Trim(),
            Department = dto.Department?.Trim(),
            IsActive = dto.IsActive
        };

        db.Users.Add(user);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex)
        {
            // Prevent crash and surface a 400/500 appropriately
            // In-memory DB shouldn't throw on unique constraints, but real DBs can.
            logger.LogError(ex, "Error creating user {Email}", dto.Email);
            return Problem(
                detail: "Failed to create user due to a data persistence error.",
                statusCode: StatusCodes.Status500InternalServerError);
        }

        var read = ToReadDto(user);
        return CreatedAtAction(nameof(GetUserById), new { id = user.Id }, read);
    }

    // PUT: /api/users/{id}
    [HttpPut("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UpdateUser(Guid id, [FromBody] UserUpdateDto dto, CancellationToken ct)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == id, ct);
        if (user is null)
        {
            logger.LogInformation("User not found for update. Id={UserId}", id);
            return NotFound();
        }

        if (!string.Equals(user.Email, dto.Email, StringComparison.OrdinalIgnoreCase))
        {
            var exists = await db.Users.AnyAsync(u => u.Email == dto.Email && u.Id != id, ct);
            if (exists)
            {
                ModelState.AddModelError(nameof(dto.Email), "Email is already in use.");
                return ValidationProblem(ModelState);
            }
        }

        user.FirstName = dto.FirstName.Trim();
        user.LastName = dto.LastName.Trim();
        user.Email = dto.Email.Trim();
        user.Department = dto.Department?.Trim();
        user.IsActive = dto.IsActive;

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex)
        {
            logger.LogError(ex, "Error updating user {UserId}", id);
            return Problem(
                detail: "Failed to update user due to a data persistence error.",
                statusCode: StatusCodes.Status500InternalServerError);
        }

        return NoContent();
    }

    // DELETE: /api/users/{id}
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteUser(Guid id, CancellationToken ct)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == id, ct);
        if (user is null)
        {
            logger.LogInformation("User not found for delete. Id={UserId}", id);
            return NotFound();
        }

        db.Users.Remove(user);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex)
        {
            logger.LogError(ex, "Error deleting user {UserId}", id);
            return Problem(
                detail: "Failed to delete user due to a data persistence error.",
                statusCode: StatusCodes.Status500InternalServerError);
        }

        return NoContent();
    }

    private static UserReadDto ToReadDto(User u) =>
        new(u.Id, u.FirstName, u.LastName, u.Email, u.Department, u.IsActive, u.CreatedAtUtc, u.UpdatedAtUtc);
}