using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;
using ProductApi.Api.Services;

namespace ProductApi.Api.Controllers;

[ApiController]
[ApiVersion(1.0)]
[Route("api/v{version:apiVersion}/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly ITokenService _tokens;
    private readonly IUserService _users;

    public AuthController(ITokenService tokens, IUserService users)
    {
        _tokens = tokens;
        _users = users;
    }

    [HttpPost("register")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.UserName) || string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest("User name and password are required.");
        }

        if (request.Password.Length < 8)
        {
            return BadRequest("Password must be at least 8 characters.");
        }

        try
        {
            var user = await _users.RegisterAsync(
                request.UserName,
                request.Password,
                request.Role ?? "User",
                cancellationToken);

            var auth = _tokens.IssueToken(user.UserName, user.Role);
            return CreatedAtAction(nameof(Register), auth);
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(exception.Message);
        }
    }

    [HttpPost("login")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var user = await _users.ValidateCredentialsAsync(request.UserName, request.Password, cancellationToken);
        if (user is null)
        {
            return Unauthorized();
        }

        return Ok(_tokens.IssueToken(user.UserName, user.Role));
    }

    [HttpPost("refresh")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public ActionResult<AuthResponse> Refresh(RefreshTokenRequest request)
    {
        return Ok(_tokens.Refresh(request.RefreshToken));
    }
}
