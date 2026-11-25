using SmallSqliteKit.Service.Data;
using SmallSqliteKit.Service.Models;
using SmallSqliteKit.Service.Services;

namespace SmallSqliteKit.Service.Jobs;

public class ServiceOfflineWatcherJob(
    ILogger<ServiceOfflineWatcherJob> logger,
    IServiceProvider serviceProvider)
    : BackgroundService
{
    private readonly List<FileSystemWatcher> _watchers = [];

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Running {Name} service", GetType().Name);
        try
        {
            await Task.Delay(1000, stoppingToken);

            await InitialiseFileWatchersAsync();
            await WaitForDbChangesAsync(stoppingToken);
        }
        catch (TaskCanceledException)
        {
            logger.LogDebug("{Name} job background service cancellation token cancelled - service stopping", GetType().Name);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred running {Name} job background service", GetType().Name);
        }

        ClearWatchers();
    }

    private async Task InitialiseFileWatchersAsync()
    {
        ClearWatchers();

        await using var scope = serviceProvider.CreateAsyncScope();
        var serviceOfflineWatcherRepository = scope.ServiceProvider.GetRequiredService<IServiceOfflineWatcherRepository>();
        foreach (var serviceOfflineWatcher in await serviceOfflineWatcherRepository.GetAllAsync())
            CreateWatcher(serviceOfflineWatcher);
    }

    private void ClearWatchers()
    {
        foreach (var watcher in _watchers)
        {
            logger.LogDebug("Removing watcher: {Path}", watcher.Path);
            watcher.Created -= OnFileEvent;
            watcher.Deleted -= OnFileEvent;
            watcher.Dispose();
        }
        _watchers.Clear();
    }

    private void CreateWatcher(ServiceOfflineWatcher serviceOfflineWatcher)
    {
        FileSystemWatcher fileSystemWatcher = new(serviceOfflineWatcher.ApplicationPath, "App_Offline.htm")
        {
            EnableRaisingEvents = true
        };
        fileSystemWatcher.Created += OnFileEvent;
        fileSystemWatcher.Deleted += OnFileEvent;
        _watchers.Add(fileSystemWatcher);
        logger.LogDebug("Created watcher: {Path}", serviceOfflineWatcher.ApplicationPath);
    }

    private async void OnFileEvent(object sender, FileSystemEventArgs e)
    {
        try
        {
            logger.LogInformation("File {ChangeType}: {FullPath}", e.ChangeType, e.FullPath);

            await using var scope = serviceProvider.CreateAsyncScope();
            var serviceOfflineWatcherRepository = scope.ServiceProvider.GetRequiredService<IServiceOfflineWatcherRepository>();
            var serviceController = scope.ServiceProvider.GetRequiredService<IServiceController>();

            var serviceOfflineWatcher = (await serviceOfflineWatcherRepository.GetAllAsync()).FirstOrDefault(w => e.FullPath.StartsWith(w.ApplicationPath));
            if (serviceOfflineWatcher == null)
            {
                logger.LogWarning("Cannot find configuration for the changed file: {Path}", e.FullPath);
                return;
            }

            logger.LogTrace("Found watcher config for change {Path}: id={Id}, Name={ServiceName}", e.FullPath, serviceOfflineWatcher.ServiceOfflineWatcherId, serviceOfflineWatcher.ServiceName);
            if (e.ChangeType == WatcherChangeTypes.Created)
            {
                logger.LogInformation("Stopping service {ServiceName}", serviceOfflineWatcher.ServiceName);
                serviceController.StopService(serviceOfflineWatcher.ServiceName);
            }
            else
            {
                logger.LogInformation("Starting service {ServiceName}", serviceOfflineWatcher.ServiceName);
                serviceController.StartService(serviceOfflineWatcher.ServiceName);
            }
        }
        catch (Exception ex)
        {
            logger.LogCritical(ex, "Error handling file event");
        }
    }

    private async Task WaitForDbChangesAsync(CancellationToken stoppingToken)
    {
        do
        {
            await using var scope = serviceProvider.CreateAsyncScope();
            var serviceOfflineWatcherChange = scope.ServiceProvider.GetRequiredService<IServiceOfflineWatcherChange>();
            var notificationToken = serviceOfflineWatcherChange.GetNewNotificationToken();
            try
            {
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken, notificationToken);
                await Task.Delay(Timeout.InfiniteTimeSpan, cts.Token);
            }
            catch (OperationCanceledException) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogInformation("Database changes notified, resetting file watchers");
                await InitialiseFileWatchersAsync();
            }
        } while (!stoppingToken.IsCancellationRequested);
    }
}