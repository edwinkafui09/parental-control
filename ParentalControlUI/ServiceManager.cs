using System.ServiceProcess;

namespace ParentalControlUI;

public enum ServiceStatus
{
    NotInstalled,
    Running,
    Stopped,
    Paused,
    Unknown
}

/// <summary>
/// Manages Windows Service operations for the ParentalControlService.
/// </summary>
public class ServiceManager
{
    private const string ServiceName = "ParentalControlService";

    public ServiceStatus GetServiceStatus()
    {
        try
        {
            using var controller = new ServiceController(ServiceName);
            return controller.Status switch
            {
                ServiceControllerStatus.Running => ServiceStatus.Running,
                ServiceControllerStatus.Stopped => ServiceStatus.Stopped,
                ServiceControllerStatus.Paused => ServiceStatus.Paused,
                ServiceControllerStatus.StartPending => ServiceStatus.Running,
                ServiceControllerStatus.StopPending => ServiceStatus.Stopped,
                _ => ServiceStatus.Unknown
            };
        }
        catch (InvalidOperationException)
        {
            // Service not installed
            return ServiceStatus.NotInstalled;
        }
        catch (Exception)
        {
            return ServiceStatus.Unknown;
        }
    }

    public bool StartService()
    {
        try
        {
            using var controller = new ServiceController(ServiceName);
            if (controller.Status == ServiceControllerStatus.Stopped)
            {
                controller.Start();
                controller.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(30));
            }

            return controller.Status == ServiceControllerStatus.Running;
        }
        catch
        {
            return false;
        }
    }

    public bool StopService()
    {
        try
        {
            using var controller = new ServiceController(ServiceName);
            if (controller.Status == ServiceControllerStatus.Running)
            {
                controller.Stop();
                controller.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(30));
            }

            return controller.Status == ServiceControllerStatus.Stopped;
        }
        catch
        {
            return false;
        }
    }
}
