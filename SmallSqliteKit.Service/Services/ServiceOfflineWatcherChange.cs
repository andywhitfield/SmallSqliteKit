namespace SmallSqliteKit.Service.Services;

public class ServiceOfflineWatcherChange : IServiceOfflineWatcherChange
{
    private readonly List<CancellationTokenSource> _cancellationTokenSources = [];

    public void Notify()
    {
        List<CancellationTokenSource> toRemove = [];
        _cancellationTokenSources.ForEach(cts =>
        {
            if (cts.IsCancellationRequested)
            {
                cts.Dispose();
                toRemove.Add(cts);
            }
            else
            {
                cts.Cancel();
            }
        });

        foreach (var cts in toRemove)
            _cancellationTokenSources.Remove(cts);
    }

    public CancellationToken GetNewNotificationToken()
    {
        CancellationTokenSource cts = new();
        _cancellationTokenSources.Add(cts);
        return cts.Token;
    }
}
