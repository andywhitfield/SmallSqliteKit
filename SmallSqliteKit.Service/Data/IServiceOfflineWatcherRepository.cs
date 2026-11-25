using SmallSqliteKit.Service.Models;

namespace SmallSqliteKit.Service.Data;

public interface IServiceOfflineWatcherRepository
{
    Task<List<ServiceOfflineWatcher>> GetAllAsync();
    Task<ServiceOfflineWatcher?> GetAsync(int serviceOfflineWatcherId);
    Task AddAsync(string serviceName, string applicationPath, string? logFile);
    Task DeleteAsync(ServiceOfflineWatcher serviceOfflineWatcher);
    Task UpdateAsync(ServiceOfflineWatcher serviceOfflineWatcher);
}
