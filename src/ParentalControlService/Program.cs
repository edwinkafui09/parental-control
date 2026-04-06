using ParentalControl.Core.Services;
using ParentalControlService;

var builder = Host.CreateApplicationBuilder(args);

// Register Windows service infrastructure so the process can run as a service
builder.Services.AddWindowsService(options =>
{
    options.ServiceName = "ParentalControlService";
});

// Register core services
builder.Services.AddSingleton<BlocklistManager>();
builder.Services.AddSingleton<EnhancedHostsFileManager>();
builder.Services.AddSingleton<ContentAnalyzer>();
builder.Services.AddSingleton<BlockingReport>();
builder.Services.AddHostedService<ParentalControlWorker>();

var host = builder.Build();
host.Run();
