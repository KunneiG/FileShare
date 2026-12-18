namespace FileShare.Api.Models;

public record RegisterDto(string Username, string Password);
public record LoginDto(string Username, string Password);
public record AuthResponseDto(string Token, string Username, string Role);
public record RenameFileDto(string NewName);
public record ShareRequestDto(DateTime? ExpiresAt, int? MaxDownloads);
public record ShareResponseDto(string Token, DateTime? ExpiresAt, int? MaxDownloads);