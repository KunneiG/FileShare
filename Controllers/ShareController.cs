using FileShare.Api.Data;
using FileShare.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FileShare.Api.Controllers;

[ApiController]
[Route("api/share")]
public class ShareController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IFileStorageService _storage;

    public ShareController(AppDbContext db, IFileStorageService storage)
    {
        _db = db;
        _storage = storage;
    }

    [HttpGet("{token}")]
    [AllowAnonymous]
    public async Task<IActionResult> Download(string token)
    {
        var link = await _db.ShareLinks
            .Include(s => s.File)
            .FirstOrDefaultAsync(s => s.Token == token);

        if (link == null) return NotFound(new { error = "Ссылка не найдена" });
        if (link.ExpiresAt != null && link.ExpiresAt < DateTime.UtcNow)
            return StatusCode(410, new { error = "Срок действия ссылки истёк" });
        if (link.MaxDownloads != null && link.DownloadCount >= link.MaxDownloads)
            return Forbid();

        link.DownloadCount++;
        await _db.SaveChangesAsync();

        var path = _storage.GetFilePath(link.File.OwnerId, link.File.StoredName);
        if (!System.IO.File.Exists(path)) return NotFound();

        return PhysicalFile(path, link.File.MimeType, link.File.OriginalName, enableRangeProcessing: true);
    }
}