using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using ReturnDesk.Api.Endpoints;
using ReturnDesk.Application;
using ReturnDesk.Infrastructure;
using ReturnDesk.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddInfrastructure(policies: builder.Configuration.GetSection("Policies").Get<PolicyOptions>());
var jwtKey = builder.Configuration["Jwt:Key"] ?? throw new InvalidOperationException("JWT Key is not configured. Set it with user-secrets.");
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "ReturnDesk";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "ReturnDeskClient";
builder.Services.AddIdentityCore<IdentityUser>(options =>
{
    options.Password.RequiredLength = 8; options.Password.RequireDigit = true; options.Password.RequireUppercase = true;
    options.Password.RequireLowercase = true; options.Password.RequireNonAlphanumeric = true; options.User.RequireUniqueEmail = true;
}).AddRoles<IdentityRole>().AddEntityFrameworkStores<ReturnDeskDbContext>().AddSignInManager().AddDefaultTokenProviders();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options => options.TokenValidationParameters = new TokenValidationParameters
{
    ValidateIssuer = true, ValidateAudience = true, ValidateLifetime = true, ValidateIssuerSigningKey = true,
    ValidIssuer = jwtIssuer, ValidAudience = jwtAudience, IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)), ClockSkew = TimeSpan.Zero
});
builder.Services.AddAuthorization(options => { options.AddPolicy("CustomerOnly", policy => policy.RequireRole("Customer")); options.AddPolicy("StaffOnly", policy => policy.RequireRole("Staff")); });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme { Name = "Authorization", Type = SecuritySchemeType.Http, Scheme = "bearer", BearerFormat = "JWT", In = ParameterLocation.Header, Description = "Enter your JWT token." });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement { { new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } }, Array.Empty<string>() } });
});
builder.Services.AddCors(options => options.AddPolicy("AllowBlazor", policy => policy.WithOrigins("http://localhost:5164", "http://localhost:5165", "https://localhost:7170").AllowAnyHeader().AllowAnyMethod()));
var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider; var db = services.GetRequiredService<ReturnDeskDbContext>();
    await db.Database.MigrateAsync(); await DbSeeder.SeedIfEmptyAsync(db);
    var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
    foreach (var role in new[] { "Customer", "Staff" }) if (!await roles.RoleExistsAsync(role)) await roles.CreateAsync(new IdentityRole(role));
    var staffEmail = builder.Configuration["Staff:Email"]; var staffPassword = builder.Configuration["Staff:Password"];
    if (!string.IsNullOrWhiteSpace(staffEmail) && !string.IsNullOrWhiteSpace(staffPassword))
    {
        var users = services.GetRequiredService<UserManager<IdentityUser>>();
        var staff = await users.FindByEmailAsync(staffEmail);
        if (staff is null)
        {
            staff = new IdentityUser { UserName = staffEmail, Email = staffEmail, EmailConfirmed = true };
            var created = await users.CreateAsync(staff, staffPassword);
            if (!created.Succeeded) throw new InvalidOperationException("Configured Staff account could not be created: " + string.Join("; ", created.Errors.Select(e => e.Description)));
        }
        if (!await users.IsInRoleAsync(staff, "Staff")) await users.AddToRoleAsync(staff, "Staff");
    }
}
if (app.Environment.IsDevelopment()) { app.UseSwagger(); app.UseSwaggerUI(); }
if (!app.Environment.IsDevelopment()) app.UseHttpsRedirection();
app.UseCors("AllowBlazor"); app.UseAuthentication(); app.UseAuthorization();
app.MapGet("/health", () => Results.Ok(new { status = "ok", app = "ReturnDesk" }));
app.MapAuthEndpoints(); app.MapCaseEndpoints();
app.Run();
