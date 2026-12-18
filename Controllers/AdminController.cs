using FileShare.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FileShare.Api.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = "Admin")]
public class AdminController : ControllerBase
{
    private readonly AppDbContext _db;

    public AdminController(AppDbContext db) => _db = db;

    [HttpGet("users")]
    public async Task<IActionResult> Users()
    {
        var users = await _db.Users
            .Select(u => new { u.Id, u.Username, u.Role, u.IsBlocked, u.CreatedAt })
            .ToListAsync();
        return Ok(users);
    }

    [HttpPost("users/{id}/block")]
    public async Task<IActionResult> Block(Guid id)
    {
        var user = await _db.Users.FindAsync(id);
        if (user == null) return NotFound();
        user.IsBlocked = !user.IsBlocked;
        await _db.SaveChangesAsync();
        return Ok(new { user.Id, user.IsBlocked });
    }

    [HttpGet("stats")]
    public async Task<IActionResult> Stats()
    {
        var totalUsers = await _db.Users.CountAsync();
        var totalFiles = await _db.Files.CountAsync();
        var totalSize = await _db.Files.SumAsync(f => f.Size);
        return Ok(new { totalUsers, totalFiles, totalSize });
    }
}