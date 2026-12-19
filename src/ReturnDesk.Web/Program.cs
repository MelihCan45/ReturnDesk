using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using ReturnDesk.Web;
using ReturnDesk.Web.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// API Base Address - API portu 5027
builder.Services.AddScoped(sp => new HttpClient
{
    BaseAddress = new Uri("http://localhost:5027/")
});

// Application services
builder.Services.AddScoped<ICaseApiService, CaseApiService>();
builder.Services.AddScoped<AuthService>();

await builder.Build().RunAsync();
