namespace SmallSqliteKit.Service.Services;

public class NoopServiceController(ILogger<NoopServiceController> logger) : IServiceController
{
    public void StartService(string serviceName) => logger.LogCritical("Not on windows, cannot start the service {ServiceName}", serviceName);
    public void StopService(string serviceName) => logger.LogCritical("Not on windows, cannot stop the service {ServiceName}", serviceName);
}
