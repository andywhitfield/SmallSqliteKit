using Microsoft.EntityFrameworkCore;
using SmallSqliteKit.Service.Models;

namespace SmallSqliteKit.Service.Data;

public class ServiceOfflineWatcherRepository(SqliteDataContext context) : IServiceOfflineWatcherRepository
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
    }

    public Task DeleteAsync(ServiceOfflineWatcher serviceOfflineWatcher)
    {
        context.ServiceOfflineWatchers.Remove(serviceOfflineWatcher);
        return context.SaveChangesAsync();
    }

    public Task UpdateAsync(ServiceOfflineWatcher serviceOfflineWatcher)
    {
        context.ServiceOfflineWatchers.Update(serviceOfflineWatcher);
        return context.SaveChangesAsync();
    }
}