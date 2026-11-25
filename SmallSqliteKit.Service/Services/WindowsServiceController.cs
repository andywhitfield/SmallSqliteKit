using System.Runtime.Versioning;
using System.ServiceProcess;

namespace SmallSqliteKit.Service.Services;

[SupportedOSPlatform("windows")]
public class WindowsServiceController(ILogger<WindowsServiceController> logger) : IServiceController
{
    public void StartService(string serviceName)
    {
        try
        {
            ServiceController sc = new(serviceName);
            if (sc.Status == ServiceControllerStatus.Running)
            {
                logger.LogInformation("Service [{ServiceName}] is already running, nothing to do.", serviceName);
                return;
            }

            logger.LogInformation("Starting service [{ServiceName}]", serviceName);
            sc.Start();

            logger.LogInformation("Service [{ServiceName}] started.", serviceName);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Could not start service [{ServiceName}]", serviceName);
        }
    }

    public void StopService(string serviceName)
    {
        try
        {
            ServiceController sc = new(serviceName);
            if (sc.Status != ServiceControllerStatus.Running)
            {
                logger.LogInformation("Service [{ServiceName}] is already stopped, nothing to do.", serviceName);
                return;
            }

            logger.LogInformation("Stopping service [{ServiceName}]", serviceName);
            sc.Stop();

            logger.LogInformation("Service [{ServiceName}] stopped.", serviceName);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Could not stop service [{ServiceName}]", serviceName);
        }
    }
}
