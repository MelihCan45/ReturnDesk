using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using ReturnDesk.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ReturnDesk.Api.Endpoints;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/auth").WithTags("Authentication");
        group.MapPost("/register", async (RegisterRequest request, UserManager<IdentityUser> users, ReturnDeskDbContext db) =>
        {
            if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
                return Results.BadRequest(new { message = "Email and password are required." });
            if (request.Password != request.ConfirmPassword)
                return Results.BadRequest(new { message = "Passwords do not match." });
            var user = new IdentityUser { UserName = request.Email.Trim(), Email = request.Email.Trim(), EmailConfirmed = true };
            var created = await users.CreateAsync(user, request.Password);
            if (!created.Succeeded) return Results.BadRequest(new { message = string.Join(" ", created.Errors.Select(e => e.Description)) });
            await users.AddToRoleAsync(user, "Customer");
            // Demo data is assigned only to the first registered customer; later accounts never inherit it.
            if (!await db.Orders.AnyAsync(o => o.CustomerUserId != null))
            {
                var sampleOrders = await db.Orders.Where(o => o.CustomerUserId == null).ToListAsync();
                foreach (var order in sampleOrders) { order.CustomerUserId = user.Id; order.CustomerName = request.Email.Trim(); }
                await db.SaveChangesAsync();
            }
            return Results.Ok(new { message = "Registration successful. You can now sign in." });
        });
        group.MapPost("/login", async (LoginRequest request, UserManager<IdentityUser> users, SignInManager<IdentityUser> signIn, IConfiguration config) =>
        {
            var user = await users.FindByEmailAsync(request.Email ?? string.Empty);
            if (user is null) return Results.Unauthorized();
            var passwordCheck = await signIn.CheckPasswordSignInAsync(user, request.Password ?? string.Empty, lockoutOnFailure: true);
            if (passwordCheck.IsLockedOut) return Results.Json(new { message = "Too many failed attempts. Try again in a few minutes." }, statusCode: StatusCodes.Status423Locked);
            if (!passwordCheck.Succeeded) return Results.Unauthorized();
            var roles = await users.GetRolesAsync(user);
            var claims = new List<Claim> { new(JwtRegisteredClaimNames.Sub, user.Id), new(ClaimTypes.NameIdentifier, user.Id), new(ClaimTypes.Name, user.Email ?? user.Id), new(ClaimTypes.Email, user.Email ?? ""), new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()) };
            claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:Key"]!));
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
            var token = new JwtSecurityToken(config["Jwt:Issuer"], config["Jwt:Audience"], claims, expires: DateTime.UtcNow.AddHours(2), signingCredentials: credentials);
            return Results.Ok(new { token = new JwtSecurityTokenHandler().WriteToken(token), email = user.Email, roles });
        });
        group.MapGet("/me", (ClaimsPrincipal user) => Results.Ok(new { id = user.FindFirstValue(ClaimTypes.NameIdentifier), email = user.FindFirstValue(ClaimTypes.Email), roles = user.FindAll(ClaimTypes.Role).Select(c => c.Value) })).RequireAuthorization();
    }
    public record RegisterRequest(string Email, string Password, string ConfirmPassword);
    public record LoginRequest(string? Email, string? Password);
}
