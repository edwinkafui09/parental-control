using ParentalControlService;

IHost host = Host.CreateDefaultBuilder(args)
    .UseWindowsService(options =>
    {
        options.ServiceName = "ParentalControlService";
    })
    .ConfigureServices(services =>
    {
        services.AddHostedService<ParentalControlWorker>();
        services.AddSingleton<HostsFileManager>();
        services.AddSingleton<BlocklistManager>();
        services.AddSingleton<ConfigManager>();
    })
    .ConfigureLogging(logging =>
    {
        logging.AddEventLog(settings =>
        {
            settings.SourceName = "ParentalControlService";
        });
    })
    .Build();

host.Run();
