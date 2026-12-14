
using FHH_Demo_WinCC.Data;
using FHH_Demo_WinCC.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Enable Windows Service hosting.
builder.Host.UseWindowsService();

// MVC Services
builder.Services.AddControllersWithViews();

// SQL Server Database
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")
    ));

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

var app = builder.Build();

// HTTP Request Pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

// Default MVC Route
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
