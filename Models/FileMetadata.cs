namespace FileShare.Api.Models;

public class FileMetadata
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string OriginalName { get; set; } = string.Empty;
    public string StoredName { get; set; } = string.Empty; // GUID + расширение
    public long Size { get; set; }
    public string MimeType { get; set; } = string.Empty;
    public string Sha256 { get; set; } = string.Empty;
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
    public Guid OwnerId { get; set; }
    public User Owner { get; set; } = null!;
    public bool IsPublic { get; set; }
    public List<ShareLink> ShareLinks { get; set; } = new();
}