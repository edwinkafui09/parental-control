using ParentalControlCore;
using ParentalControlService;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddWindowsService(options =>
{
    options.ServiceName = "ParentalControlService";
});

// Register core services
builder.Services.AddSingleton<BlocklistManager>();
builder.Services.AddSingleton<ContentAnalyzer>();
builder.Services.AddSingleton<AuditLogger>();
builder.Services.AddSingleton<BlockingReport>();
builder.Services.AddSingleton<HostsFileManager>();
builder.Services.AddSingleton<CircumventionDetector>();
builder.Services.AddHttpClient<SafeBrowsingService>();
builder.Services.AddSingleton<ContentFilterService>(sp =>
    new ContentFilterService(
        sp.GetRequiredService<BlocklistManager>(),
        sp.GetRequiredService<ContentAnalyzer>(),
        sp.GetRequiredService<AuditLogger>(),
        sp.GetRequiredService<SafeBrowsingService>(),
        sp.GetRequiredService<ILogger<ContentFilterService>>()
    ));

builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();

