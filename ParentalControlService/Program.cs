using System;
using System.Runtime.Versioning;

if (OperatingSystem.IsWindows())
{
    RunWindowsService();
}
else
{
    Console.WriteLine("This service only runs on Windows.");
}

[SupportedOSPlatform("windows")]
static void RunWindowsService()
{
    ParentalControlService.RunAsService();
}
