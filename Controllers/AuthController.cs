using FileShare.Api.Models;
using FileShare.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace FileShare.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _auth;

    public AuthController(IAuthService auth) => _auth = auth;

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterDto dto)
    {
        var user = await _auth.RegisterAsync(dto.Username, dto.Password);
        if (user == null) return BadRequest(new { error = "Пользователь уже существует" });
        var token = _auth.GenerateJwtToken(user);
        return Ok(new AuthResponseDto(token, user.Username, user.Role));
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginDto dto)
    {
        var user = await _auth.LoginAsync(dto.Username, dto.Password);
        if (user == null) return Unauthorized(new { error = "Неверные данные или блокировка" });
        var token = _auth.GenerateJwtToken(user);
        return Ok(new AuthResponseDto(token, user.Username, user.Role));
    }
}