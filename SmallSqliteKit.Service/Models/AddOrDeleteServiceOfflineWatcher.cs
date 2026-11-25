namespace SmallSqliteKit.Service.Models;

public class AddOrDeleteServiceOfflineWatcher
{
    public int? Delete { get; set; }
    public int? SaveUpdate { get; set; }
    public int? Update { get; set; }
    public string? Add { get; set; }
    public string? Cancel { get; set; }
    public ServiceOfflineWatcher? NewServiceOfflineWatcherModel { get; set; }
}