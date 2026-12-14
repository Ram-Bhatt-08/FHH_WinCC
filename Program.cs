
using FHH_Demo_WinCC.Data;
using FHH_Demo_WinCC.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// MVC Services
builder.Services.AddControllersWithViews();

// Railway / SQL Server Database Configuration
var connectionString =
    builder.Configuration.GetConnectionString("DefaultConnection");

if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "DefaultConnection is missing. Please configure " +
        "ConnectionStrings__DefaultConnection in Railway Variables."
    );
}

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString)
);

// WinCC REST API Service
builder.Services.AddHttpClient<WinCCRestService>();

// AI Analysis Service (DeepSeek)
builder.Services.AddHttpClient<AIAnalysisService>();

// Email Alert Service
builder.Services.AddSingleton<EmailAlertService>();

// LIR Report Service
builder.Services.AddScoped<LIRReportService>();

// Teams Alert Service
builder.Services.AddHttpClient();
builder.Services.AddSingleton<ITeamsAlertService, TeamsAlertService>();

// WinCC Background Service
builder.Services.AddHostedService<WinCCBackgroundService>();

// Railway Port Configuration
var port = Environment.GetEnvironmentVariable("PORT");

if (!string.IsNullOrWhiteSpace(port))
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
}

var app = builder.Build();

// HTTP Request Pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// HTTPS Redirection
// Railway normally handles external HTTPS at its proxy.
if (string.IsNullOrWhiteSpace(port))
{
    app.UseHttpsRedirection();
}

app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

// Default MVC Route
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}"
);

app.Run();
