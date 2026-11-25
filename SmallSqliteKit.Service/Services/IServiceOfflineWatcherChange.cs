namespace SmallSqliteKit.Service.Services;

public interface IServiceOfflineWatcherChange
{
    void Notify();
    CancellationToken GetNewNotificationToken();
}
