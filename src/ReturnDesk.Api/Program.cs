using ReturnDesk.Api.Endpoints;
using ReturnDesk.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Infrastructure services (repositories, adapters, application services)
builder.Services.AddInfrastructure();

// Swagger/OpenAPI
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// CORS for Blazor WebAssembly
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowBlazor", policy =>
    {
        policy.WithOrigins("http://localhost:5164", "https://localhost:7170") // Blazor Web (launchSettings.json)
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var app = builder.Build();

// Swagger UI
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Geliştirmede http://localhost:5027 kullanıldığı için https yönlendirmesi sadece canlıda açık
// (yönlendirme, tarayıcının CORS ön kontrolünü bozar)
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}
app.UseCors("AllowBlazor");

// Health check
app.MapGet("/health", () => Results.Ok(new { status = "ok", app = "ReturnDesk" }));

// API Endpoints
app.MapCaseEndpoints();

app.Run();