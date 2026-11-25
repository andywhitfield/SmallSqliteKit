namespace SmallSqliteKit.Service.Services;

public interface IServiceController
{
    void StartService(string serviceName);
    void StopService(string serviceName);
}
