using BitAiFluent.Components;
using BitAi.Insurance.Web.Data;
using BitAi.Insurance.Web.Middleware;
using Microsoft.FluentUI.AspNetCore.Components;
using Serilog;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    Log.Information("Starting web application");

    var builder = WebApplication.CreateBuilder(args);

    // Use Serilog as the logging provider
    builder.Host.UseSerilog((context, services, configuration) => configuration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext());

    // Add services to the container.
    builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");
    builder.Services.AddRazorComponents()
        .AddInteractiveServerComponents();

    // Add HttpClient and Controllers support
    builder.Services.AddHttpClient();
    builder.Services.ConfigureHttpClientDefaults(httpBuilder =>
    {
        httpBuilder.ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
        {
            ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
        });
    });
    builder.Services.AddControllers();

    // Add Agent State Service
    builder.Services.AddScoped<BitAi.Insurance.Web.Services.AgentStateService>();

    // Register Postgres Db and Fluent UI Components
    builder.Services.AddSingleton<PostgresDb>();
    builder.Services.AddFluentUIComponents();

    var app = builder.Build();

    // Configure the HTTP request pipeline.
    if (!app.Environment.IsDevelopment())
    {
        app.UseExceptionHandler("/Error", createScopeForErrors: true);
        // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
        app.UseHsts();
    }

    app.UseHttpsRedirection();

    app.UseStaticFiles();
    app.UseAntiforgery();

    // Register Correlation ID tracking for all requests
    app.UseMiddleware<CorrelationIdMiddleware>();

    // Register custom Exception Logging Middleware right after Correlation ID so it captures exceptions with correlation ID
    app.UseMiddleware<ExceptionLoggingMiddleware>();

    app.MapControllers();

    app.MapRazorComponents<App>()
        .AddInteractiveServerRenderMode();

    // Set up AppDomain/TaskScheduler unhandled exception loggers
    AppDomain.CurrentDomain.UnhandledException += (sender, e) =>
    {
        var ex = e.ExceptionObject as Exception;
        Log.Fatal(ex, "Unhandled AppDomain Exception: {Message}", ex?.Message);
    };

    TaskScheduler.UnobservedTaskException += (sender, e) =>
    {
        Log.Fatal(e.Exception, "Unobserved Task Exception: {Message}", e.Exception.Message);
        e.SetObserved();
    };

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}
