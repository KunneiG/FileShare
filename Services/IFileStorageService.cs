namespace FileShare.Api.Services;

public interface IFileStorageService
{
    Task<(string storedName, string sha256)> SaveFileAsync(Stream fileStream, string originalName, Guid userId);
    string GetFilePath(Guid userId, string storedName);
    Task DeleteFileAsync(Guid userId, string storedName);
    bool IsExtensionAllowed(string fileName);
}