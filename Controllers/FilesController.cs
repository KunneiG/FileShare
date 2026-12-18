using System.Security.Claims;
using FileShare.Api.Data;
using FileShare.Api.Models;
using FileShare.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FileShare.Api.Controllers;

[ApiController]
[Route("api/files")]
[Authorize]
public class FilesController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IFileStorageService _storage;

    public FilesController(AppDbContext db, IFileStorageService storage)
    {
        _db = db;
        _storage = storage;
    }

    private Guid UserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var query = _db.Files.Where(f => f.OwnerId == UserId);
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(f => f.OriginalName.Contains(search));

        var total = await query.CountAsync();
        var files = await query
            .OrderByDescending(f => f.UploadedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(f => new
            {
                f.Id,
                f.OriginalName,
                f.Size,
                f.MimeType,
                f.Sha256,
                f.UploadedAt,
                f.IsPublic
            })
            .ToListAsync();

        return Ok(new { total, page, pageSize, items = files });
    }

    [HttpPost]
    [RequestSizeLimit(104_857_600)] // 100 MB
    public async Task<IActionResult> Upload(IFormFile file)
    {
        if (file == null || file.Length == 0)
            return BadRequest(new { error = "Файл не выбран" });

        if (!_storage.IsExtensionAllowed(file.FileName))
            return BadRequest(new { error = "Недопустимое расширение" });

        await using var stream = file.OpenReadStream();
        var (storedName, sha256) = await _storage.SaveFileAsync(stream, file.FileName, UserId);

        var metadata = new FileMetadata
        {
            OriginalName = file.FileName,
            StoredName = storedName,
            Size = file.Length,
            MimeType = file.ContentType,
            Sha256 = sha256,
            OwnerId = UserId
        };

        _db.Files.Add(metadata);
        await _db.SaveChangesAsync();

        return Ok(new
        {
            metadata.Id,
            metadata.OriginalName,
            metadata.Size,
            metadata.MimeType,
            metadata.Sha256,
            metadata.UploadedAt,
            metadata.OwnerId,
            metadata.IsPublic
        });
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(Guid id)
    {
        var file = await _db.Files.FirstOrDefaultAsync(f => f.Id == id && (f.OwnerId == UserId || User.IsInRole("Admin")));
        if (file == null) return NotFound();
        return Ok(file);
    }

    [HttpGet("{id}/download")]
    public async Task<IActionResult> Download(Guid id)
    {
        var file = await _db.Files.FirstOrDefaultAsync(f => f.Id == id && (f.OwnerId == UserId || f.IsPublic || User.IsInRole("Admin")));
        if (file == null) return NotFound();

        var path = _storage.GetFilePath(file.OwnerId, file.StoredName);
        if (!System.IO.File.Exists(path)) return NotFound();

        return PhysicalFile(path, file.MimeType, file.OriginalName, enableRangeProcessing: true);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var file = await _db.Files.FirstOrDefaultAsync(f => f.Id == id && f.OwnerId == UserId);
        if (file == null) return NotFound();

        await _storage.DeleteFileAsync(file.OwnerId, file.StoredName);
        _db.Files.Remove(file);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPatch("{id}")]
    public async Task<IActionResult> Rename(Guid id, [FromBody] RenameFileDto dto)
    {
        var file = await _db.Files.FirstOrDefaultAsync(f => f.Id == id && f.OwnerId == UserId);
        if (file == null) return NotFound();

        file.OriginalName = dto.NewName;
        await _db.SaveChangesAsync();
        return Ok(file);
    }

    [HttpPost("{id}/share")]
    public async Task<IActionResult> CreateShareLink(Guid id, [FromBody] ShareRequestDto dto)
    {
        var file = await _db.Files.FirstOrDefaultAsync(f => f.Id == id && f.OwnerId == UserId);
        if (file == null) return NotFound();

        var link = new ShareLink
        {
            FileId = file.Id,
            Token = Guid.NewGuid().ToString("N"),
            ExpiresAt = dto.ExpiresAt,
            MaxDownloads = dto.MaxDownloads
        };
        _db.ShareLinks.Add(link);
        await _db.SaveChangesAsync();

        return Ok(new ShareResponseDto(link.Token, link.ExpiresAt, link.MaxDownloads));
    }
}