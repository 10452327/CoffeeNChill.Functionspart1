using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Azure;
using Azure.Data.Tables;
using CoffeeNChill.Gateway.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;

namespace CoffeeNChill.Gateway.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly TableClient _usersTable;
    private readonly IConfiguration _config;

    public AuthController(IConfiguration config)
    {
        _config = config;
        var connString = config["AzureWebJobsStorage"] ?? "UseDevelopmentStorage=true";
        _usersTable = new TableClient(connString, "Users");
        _usersTable.CreateIfNotExists();
    }

    /// <summary>Registers a new user in the Users Azure Table with a BCrypt hashed password.</summary>
    /// <response code="201">User created successfully.</response>
    /// <response code="400">Invalid role or user already exists.</response>
    [HttpPost("register")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Register([FromBody] RegisterRequestDto dto)
    {
        var allowedRoles = new[] { "Admin", "Staff", "Customer" };
        var normalizedRole = allowedRoles.FirstOrDefault(r => r.Equals(dto.Role, StringComparison.OrdinalIgnoreCase));
        if (normalizedRole is null)
            return BadRequest(new { message = "Role must be Admin, Staff, or Customer." });

        var emailKey = dto.Email.Trim().ToLowerInvariant();

        // Check if email already exists across any role PartitionKey
        await foreach (var existing in _usersTable.QueryAsync<TableEntity>(u => u.RowKey == emailKey))
        {
            return BadRequest(new { message = "A user with this email already exists." });
        }

        var passwordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password);

        var entity = new TableEntity(normalizedRole, emailKey)
        {
            { "PasswordHash", passwordHash },
            { "FullName", dto.FullName.Trim() },
            { "CreatedDate", DateTime.UtcNow }
        };

        await _usersTable.AddEntityAsync(entity);

        return StatusCode(StatusCodes.Status201Created, new
        {
            message = "User registered successfully.",
            email = emailKey,
            role = normalizedRole
        });
    }

    /// <summary>Authenticates a user against the Users table and issues a signed JWT Bearer token.</summary>
    /// <response code="200">Returns signed JWT Bearer token.</response>
    /// <response code="401">Invalid email or password.</response>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginRequestDto dto)
    {
        var emailKey = dto.Email.Trim().ToLowerInvariant();
        TableEntity? userEntity = null;

        await foreach (var entity in _usersTable.QueryAsync<TableEntity>(u => u.RowKey == emailKey))
        {
            userEntity = entity;
            break;
        }

        if (userEntity is null)
            return Unauthorized(new { message = "Invalid credentials." });

        var storedHash = userEntity.GetString("PasswordHash") ?? string.Empty;
        if (!BCrypt.Net.BCrypt.Verify(dto.Password, storedHash))
            return Unauthorized(new { message = "Invalid credentials." });

        var role = userEntity.PartitionKey;
        var fullName = userEntity.GetString("FullName") ?? emailKey;
        var expiresAt = DateTime.UtcNow.AddHours(4);

        var claims = new[]
        {
            new Claim(ClaimTypes.Name, fullName),
            new Claim(ClaimTypes.Email, emailKey),
            new Claim(ClaimTypes.Role, role)
        };

        var jwtKey = _config["Jwt:Key"] ?? "SuperSecretKeyForCoffeeNChill2026!LongEnoughKey";
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"] ?? "CoffeeNChillGateway",
            audience: _config["Jwt:Audience"] ?? "CoffeeNChillClients",
            claims: claims,
            expires: expiresAt,
            signingCredentials: creds
        );

        return Ok(new AuthResponseDto
        {
            Token = new JwtSecurityTokenHandler().WriteToken(token),
            Email = emailKey,
            FullName = fullName,
            Role = role,
            ExpiresAt = expiresAt
        });
    }
}
