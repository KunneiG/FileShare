using System.Security.Cryptography;
using Microsoft.Extensions.Options;

namespace FileShare.Api.Services;

public class FileStorageService : IFileStorageService
{
    private readonly string _basePath;
    private readonly long _maxFileSize;
    private readonly HashSet<string> _allowedExtensions;

    public FileStorageService(IConfiguration configuration, IWebHostEnvironment env)
    {
        var section = configuration.GetSection("FileStorage");
        _basePath = Path.Combine(env.ContentRootPath, section["UploadPath"]!);
        _maxFileSize = long.Parse(section["MaxFileSize"]!);
        _allowedExtensions = section.GetSection("AllowedExtensions").Get<string[]>()!
            .Select(e => e.ToLowerInvariant()).ToHashSet();
        Directory.CreateDirectory(_basePath);
    }

    public bool IsExtensionAllowed(string fileName)
    {
        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        return _allowedExtensions.Contains(ext);
    }

    public async Task<(string storedName, string sha256)> SaveFileAsync(Stream fileStream, string originalName, Guid userId)
    {
        if (!IsExtensionAllowed(originalName))
            throw new InvalidOperationException("Недопустимое расширение файла.");

        // Защита от path traversal: имя на диске = GUID + расширение
        var extension = Path.GetExtension(originalName);
        var storedName = $"{Guid.NewGuid()}{extension}";

        var userFolder = Path.Combine(_basePath, userId.ToString());
        Directory.CreateDirectory(userFolder);

        var fullPath = Path.Combine(userFolder, storedName);
        if (!fullPath.StartsWith(_basePath, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Path traversal detected.");

        using var sha256 = SHA256.Create();
        await using var fileStreamOut = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write);
        var buffer = new byte[81920];
        int bytesRead;
        long totalBytes = 0;

        while ((bytesRead = await fileStream.ReadAsync(buffer)) > 0)
        {
            totalBytes += bytesRead;
            if (totalBytes > _maxFileSize)
            {
                fileStreamOut.Close();
                System.IO.File.Delete(fullPath);
                throw new InvalidOperationException("Файл превышает максимальный размер.");
            }
            await fileStreamOut.WriteAsync(buffer.AsMemory(0, bytesRead));
            sha256.TransformBlock(buffer, 0, bytesRead, null, 0);
        }
        sha256.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
        var hash = Convert.ToHexString(sha256.Hash).ToLowerInvariant();

        return (storedName, hash);
    }

    public string GetFilePath(Guid userId, string storedName)
        => Path.Combine(_basePath, userId.ToString(), storedName);

    public Task DeleteFileAsync(Guid userId, string storedName)
    {
        var path = GetFilePath(userId, storedName);
        if (System.IO.File.Exists(path))
            System.IO.File.Delete(path);
        return Task.CompletedTask;
    }
}