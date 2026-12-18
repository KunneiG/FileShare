using FileShare.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace FileShare.Api.Services;

public class CleanupService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<CleanupService> _logger;

    // Внедряем только IServiceScopeFactory и ILogger, которые являются Singleton
    public CleanupService(IServiceScopeFactory scopeFactory, ILogger<CleanupService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CleanupExpiredAsync();
                _logger.LogInformation("Cleanup completed at {Time}", DateTime.UtcNow);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Cleanup error");
            }
            await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
        }
    }

    private async Task CleanupExpiredAsync()
    {
        // Создаем новый scope для каждого запуска очистки
        using var scope = _scopeFactory.CreateScope();
        // Получаем Scoped-сервисы из этого scope
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var storage = scope.ServiceProvider.GetRequiredService<IFileStorageService>();

        var expiredLinks = await db.ShareLinks
            .Where(s => s.ExpiresAt != null && s.ExpiresAt < DateTime.UtcNow)
            .Include(s => s.File)
            .ToListAsync();

        foreach (var link in expiredLinks)
        {
            var file = link.File;
            var remainingLinks = await db.ShareLinks
                .CountAsync(s => s.FileId == file.Id && s.Id != link.Id);

            if (remainingLinks == 0 && !file.IsPublic)
            {
                await storage.DeleteFileAsync(file.OwnerId, file.StoredName);
                db.Files.Remove(file);
            }
            db.ShareLinks.Remove(link);
        }
        await db.SaveChangesAsync();
    }
}