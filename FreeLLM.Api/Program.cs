using System.Diagnostics;
using FreeLLM.Api.Hubs;
using FreeLLM.Api.Services;
using Microsoft.Extensions.Logging.Console;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Add SignalR
builder.Services.AddSignalR();

// Real console logging with timestamps (visible in the terminal / launcher log).
builder.Logging.ClearProviders();
builder.Logging.AddSimpleConsole(options =>
{
    options.SingleLine = false;
    options.TimestampFormat = "[HH:mm:ss] ";
    options.UseUtcTimestamp = false;
    options.ColorBehavior = LoggerColorBehavior.Enabled;
});
builder.Logging.SetMinimumLevel(LogLevel.Information);
builder.Logging.AddFilter("Microsoft.AspNetCore", LogLevel.Warning);

// Add services
builder.Services.AddSingleton<ProcessManager>();
builder.Services.AddSingleton<Config>(_ => Config.GetConfig());

var app = builder.Build();
var startupLogger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("FreeLLM.Api");

// ── Request/response logging middleware ──────────────────────────────
app.Use(async (context, next) =>
{
    var sw = Stopwatch.StartNew();
    var method = context.Request.Method;
    var path = context.Request.Path + context.Request.QueryString;
    try
    {
        await next();
        sw.Stop();
        var status = context.Response.StatusCode;
        if (path.StartsWith("/statusHub", StringComparison.OrdinalIgnoreCase))
            return; // avoid noisy SignalR negotiate/connect spam

        var level = status >= 500 ? LogLevel.Error : status >= 400 ? LogLevel.Warning : LogLevel.Information;
        startupLogger.Log(level, "HTTP {Method} {Path} -> {Status} ({Elapsed} мс)",
            method, path, status, sw.ElapsedMilliseconds);
    }
    catch (Exception ex)
    {
        sw.Stop();
        startupLogger.LogError(ex, "HTTP {Method} {Path} failed after {Elapsed} мс",
            method, path, sw.ElapsedMilliseconds);
        if (!context.Response.HasStarted)
        {
            context.Response.StatusCode = 500;
            context.Response.ContentType = "application/json; charset=utf-8";
            await context.Response.WriteAsync("{\"error\":\"Internal server error\"}");
        }
    }
});

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// CORS — allow WebView2 and local requests
app.UseCors(policy => policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());

// Serve www/ as static dashboard (index.html, styles.css, script.js)
var wwwPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "www");
if (!Directory.Exists(wwwPath))
{
    // Fallback: try project-relative path (during development)
    var projectWww = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", "..", "www");
    if (Directory.Exists(projectWww))
        wwwPath = projectWww;
}

if (Directory.Exists(wwwPath))
{
    var wwwProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(wwwPath);
    app.UseDefaultFiles(new DefaultFilesOptions { FileProvider = wwwProvider });
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = wwwProvider,
        RequestPath = "",
    });
}
else
{
    startupLogger.LogWarning("Каталог www не найден — веб-интерфейс недоступен");
}

app.UseHttpsRedirection();
app.UseAuthorization();

// Map SignalR hub
app.MapHub<StatusHub>("/statusHub");

app.MapControllers();

// Startup diagnostics
var cfg = app.Services.GetRequiredService<Config>();
var urls = app.Configuration["ASPNETCORE_URLS"]
    ?? app.Configuration["urls"]
    ?? string.Join(", ", app.Urls);
startupLogger.LogInformation("FreeLLM API запущен");
startupLogger.LogInformation("Адрес: {Urls}", string.IsNullOrWhiteSpace(urls) ? "(по умолчанию)" : urls);
startupLogger.LogInformation("free-llm: {Path}", cfg.FreeLlmPath ?? "не найден");
startupLogger.LogInformation("Панель free-llm: {Url}", cfg.DashboardUrl);
startupLogger.LogInformation("Статика www: {Www}", Directory.Exists(wwwPath) ? wwwPath : "не найдена");

app.Lifetime.ApplicationStopping.Register(() =>
    startupLogger.LogInformation("FreeLLM API останавливается"));

app.Run();
