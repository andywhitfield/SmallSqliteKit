using Microsoft.EntityFrameworkCore;
using SmallSqliteKit.Service.Models;
using SmallSqliteKit.Service.Services;

namespace SmallSqliteKit.Service.Data;

public class ServiceOfflineWatcherRepository(SqliteDataContext context, IServiceOfflineWatcherChange serviceOfflineWatcherChange) : IServiceOfflineWatcherRepository
{
    public Task<List<ServiceOfflineWatcher>> GetAllAsync() => context.ServiceOfflineWatchers.ToListAsync();

    public Task<ServiceOfflineWatcher?> GetAsync(int serviceOfflineWatcherId) => context.ServiceOfflineWatchers.FindAsync(serviceOfflineWatcherId).AsTask();

    public async Task AddAsync(string serviceName, string applicationPath, string? logFile)
    {
        await context.ServiceOfflineWatchers.AddAsync(new()
        {
            ServiceName = serviceName,
            ApplicationPath = applicationPath,
            LogFile = logFile
        });
        await context.SaveChangesAsync();
        serviceOfflineWatcherChange.Notify();
    }

    public async Task DeleteAsync(ServiceOfflineWatcher serviceOfflineWatcher)
    {
        context.ServiceOfflineWatchers.Remove(serviceOfflineWatcher);
        await context.SaveChangesAsync();
        serviceOfflineWatcherChange.Notify();
    }

    public async Task UpdateAsync(ServiceOfflineWatcher serviceOfflineWatcher)
    {
        context.ServiceOfflineWatchers.Update(serviceOfflineWatcher);
        await context.SaveChangesAsync();
        serviceOfflineWatcherChange.Notify();
    }
}
