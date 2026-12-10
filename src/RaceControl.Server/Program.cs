using System.Net;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.AuthenticatedEncryption;
using Microsoft.AspNetCore.DataProtection.AuthenticatedEncryption.ConfigurationModel;
using Microsoft.AspNetCore.OData;
using Microsoft.EntityFrameworkCore;
using Quartz;
using RaceControl.Database;
using RaceControl.Database.Entities;
using RaceControl.Server;
using RaceControl.Server.Championships;
using RaceControl.Server.Hubs;
using RaceControl.Server.Jobs;
using RaceControl.Server.Mapping;
using RaceControl.Server.Middleware;
using RaceControl.Server.Services;
using Serilog;
using Serilog.Settings.Configuration;

var tokenSource = new CancellationTokenSource();

// Create a new WebApplication builder and load Environment Variables and the appsettings.json file
// into the configuration.
var builder = WebApplication.CreateSlimBuilder(args);
builder.Configuration.SetBasePath(Environment.CurrentDirectory);
builder.Configuration.AddJsonFile("appsettings.json", optional: true, reloadOnChange: true);
builder.Configuration.AddEnvironmentVariables();

// Add app key storage & set encryptor configuration
builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine("storage", "keys")))
    .UseCryptographicAlgorithms(new AuthenticatedEncryptorConfiguration
    {
        EncryptionAlgorithm = EncryptionAlgorithm.AES_256_CBC,
        ValidationAlgorithm = ValidationAlgorithm.HMACSHA256
    });

// Create a new logger instance with the app configuration
builder.Services.AddSerilog(configuration =>
    configuration.ReadFrom
        .Configuration(
            builder.Configuration,
            new ConfigurationReaderOptions(ConfigurationAssemblySource.AlwaysScanDllFiles)
        )
);

// Load normal & OData controllers
builder.Services.AddControllers()
    .AddOData(options =>
    {
        options.TimeZone = TimeZoneInfo.Utc;
        options.EnableQueryFeatures(100).AddRouteComponents(routePrefix: "odata", model: EdmModelConfig.GetEdmModel());
    });

// Configure automapper.
builder.Services.AddAutoMapper(cfg =>
{
    cfg.AddProfile<LiveTimingDtoToEntityMapping>();
    cfg.AddProfile<EntityToDtoMapping>();
});

// Load signalr hubs and services to the web application.
builder.Services.AddSignalR();
builder.Services.AddRazorPages();
builder.Services.AddHostedService<EfCoreWarmupService>();
builder.Services.AddHostedService<FlagBroadcastService>();
builder.Services.AddSingleton(tokenSource);
builder.Services.AddSingleton<ITrackStatusService, TrackStatusService>();
builder.Services.AddSingleton<IChampionshipService, ChampionshipService>();

// Create HTTP clients.
builder.Services.AddHttpClient("Formula1Api", httpClient =>
{
    httpClient.BaseAddress = new Uri("https://api.formula1.com/");
    httpClient.DefaultRequestHeaders.Add("locale", "en");
    httpClient.DefaultRequestHeaders.Add("Accept", "application/json");
}).ConfigurePrimaryHttpMessageHandler(handler => new SocketsHttpHandler
    {
        AutomaticDecompression = DecompressionMethods.All
    });

// Add the supported racing championships.
builder.Services.AddSingleton<IChampionship, F1Academy>();
builder.Services.AddSingleton<IChampionship, Formula1>();
builder.Services.AddSingleton<IChampionship, Formula2>();
builder.Services.AddSingleton<IChampionship, Formula3>();

// Create the database connection and add the app database context to the services.
builder.Services.AddDbContextPool<RaceControlContext>(opts => opts
    .UseNpgsql(builder.Configuration["DATABASE_URL"], optionsBuilder =>
    {
        optionsBuilder.MigrationsAssembly("RaceControl.Database");
        optionsBuilder.MapEnum<MessageCategory>();
        optionsBuilder.MapEnum<MessageScope>();
        optionsBuilder.MapEnum<SessionType>();
    })
    .UseSnakeCaseNamingConvention()
);

// Add all the Quartz jobs with their job trigger to the Quartz service.
builder.Services.AddQuartz(quartz =>
{
    quartz.ScheduleJob<SyncSessionsJob>(trigger => trigger
        .WithIdentity("SyncSessionsJob-trigger")
        .WithCronSchedule("0 0 2 ? * SUN,THU,FRI,SAT *")
    );

    quartz.ScheduleJob<FetchActiveSessionJob>(trigger => trigger
        .WithIdentity("FetchActiveSessionJob-trigger")
        .WithCronSchedule("0 * * ? * SUN,THU,FRI,SAT,MON *")
    );
});

builder.AddQuartzHostedService(q => q.WaitForJobsToComplete = true);

// Create a Web Application object from the Web Application Builder.
var app = builder.Build();
app.UseStaticFiles();
app.UseRouting();
app.UseRobotsTxt(app.Environment);

// Add App lifetime events
app.Lifetime.ApplicationStopping.Register(tokenSource.Cancel);

// Map controller & related web data
app.MapControllers();
app.MapRazorPages();
app.MapDefaultControllerRoute();
app.MapStaticAssets();

// Map SignalR Hubs to app
app.MapHub<RaceControlHub>("/signalr");

// Add Cancel press event.
Console.CancelKeyPress += (_, eventArgs) =>
{
    tokenSource.Cancel();
    eventArgs.Cancel = true;
};

app.Logger.LogInformation("[Race Control] Starting Application");
await app.RunAsync();