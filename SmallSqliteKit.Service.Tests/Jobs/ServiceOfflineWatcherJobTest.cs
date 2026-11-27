using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using SmallSqliteKit.Service.Data;
using SmallSqliteKit.Service.Jobs;
using SmallSqliteKit.Service.Services;

namespace SmallSqliteKit.Service.Tests.Jobs;

[TestClass]
public class ServiceOfflineWatcherJobTest
{
    private DirectoryInfo? _testServiceFolder;
    private DirectoryInfo? _testServiceFolder2;
    private ServiceProvider? _serviceProvider;
    private readonly Mock<IServiceController> _serviceControllerMock = new();

    [TestInitialize]
    public async Task SetupAsync()
    {
        _testServiceFolder = Directory.CreateTempSubdirectory();

        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>() { { "ConnectionStrings:SmallSqliteKit", $"DataSource=file:mem{Guid.NewGuid():N}?mode=memory&cache=shared" } }).Build();
        _serviceProvider = new ServiceCollection()
            .AddLogging(c => c.AddSimpleConsole(sc => sc.TimestampFormat = "HH:mm:ss.fff ").SetMinimumLevel(LogLevel.Trace))
            .AddSingleton<IConfiguration>(config)
            .AddSingleton<IServiceOfflineWatcherChange, ServiceOfflineWatcherChange>()
            .AddDbContext<SqliteDataContext>()
            .AddTransient<IServiceOfflineWatcherRepository, ServiceOfflineWatcherRepository>()
            .AddTransient<ServiceOfflineWatcherJob>()
            .AddTransient(_ => _serviceControllerMock.Object)
            .BuildServiceProvider();

        await using var serviceScope = _serviceProvider.CreateAsyncScope();
        var db = serviceScope.ServiceProvider.GetRequiredService<SqliteDataContext>();
        await db.Database.MigrateAsync();

        db.ServiceOfflineWatchers.Add(new() { ServiceName = "test-service", ApplicationPath = _testServiceFolder.FullName });
        await db.SaveChangesAsync();
    }

    [TestMethod]
    public async Task Should_stop_service_when_app_offline_file_is_created()
    {
        CancellationTokenSource stoppingTokenSource = new();

        await using var serviceScope = _serviceProvider!.CreateAsyncScope();
        var job = serviceScope.ServiceProvider.GetRequiredService<ServiceOfflineWatcherJob>();
        await job.StartAsync(stoppingTokenSource.Token);
        await Task.Delay(1500); // wait for the service to start and create the watcher

        await File.WriteAllBytesAsync(Path.Combine(_testServiceFolder!.FullName, "App_Offline.htm"), []);

        CancellationTokenSource stopServiceCalled = new();
        _serviceControllerMock.Setup(x => x.StopService(It.IsAny<string>())).Callback(stopServiceCalled.Cancel);

        try
        {
            // wait for the background job to trigger the stop of the service
            await Task.Delay(1000, stopServiceCalled.Token); // wait for stop to be called, or up to 1s
        }
        catch (TaskCanceledException) { }
        _serviceControllerMock.Verify(x => x.StopService("test-service"), Times.Once());
        _serviceControllerMock.VerifyNoOtherCalls();

        stoppingTokenSource.Cancel();
        await job.StopAsync(stoppingTokenSource.Token);
    }

    [TestMethod]
    public async Task Should_start_service_when_app_offline_file_is_deleted()
    {
        CancellationTokenSource stoppingTokenSource = new();

        var appOfflineFile = Path.Combine(_testServiceFolder!.FullName, "App_Offline.htm");
        await File.WriteAllBytesAsync(appOfflineFile, []);

        await using var serviceScope = _serviceProvider!.CreateAsyncScope();
        var job = serviceScope.ServiceProvider.GetRequiredService<ServiceOfflineWatcherJob>();
        await job.StartAsync(stoppingTokenSource.Token);

        CancellationTokenSource stopServiceCalled = new();
        _serviceControllerMock.Setup(x => x.StopService(It.IsAny<string>())).Callback(stopServiceCalled.Cancel);
        try
        {
            // wait for the background job to trigger the stop of the service
            await Task.Delay(1500, stopServiceCalled.Token); // wait for stop to be called, or up to 1.5s
        }
        catch (TaskCanceledException) { }

        // now delete the offline file
        File.Delete(appOfflineFile);

        CancellationTokenSource startServiceCalled = new();
        _serviceControllerMock.Setup(x => x.StartService(It.IsAny<string>())).Callback(startServiceCalled.Cancel);

        try
        {
            // wait for the background job to trigger the start of the service
            await Task.Delay(1000, startServiceCalled.Token); // wait for start to be called, or up to 1s
        }
        catch (TaskCanceledException) { }
        _serviceControllerMock.Verify(x => x.StopService("test-service"), Times.Once());
        _serviceControllerMock.Verify(x => x.StartService("test-service"), Times.Once());
        _serviceControllerMock.VerifyNoOtherCalls();

        stoppingTokenSource.Cancel();
        await job.StopAsync(stoppingTokenSource.Token);
    }

    [TestMethod]
    public async Task Given_newly_added_service_Should_stop_service_when_app_offline_file_is_created()
    {
        CancellationTokenSource stoppingTokenSource = new();

        await using var serviceScope = _serviceProvider!.CreateAsyncScope();
        var job = serviceScope.ServiceProvider.GetRequiredService<ServiceOfflineWatcherJob>();
        await job.StartAsync(stoppingTokenSource.Token);
        await Task.Delay(1500); // wait for the service to start and create the initial watcher

        // add a new watcher service
        _testServiceFolder2 = Directory.CreateTempSubdirectory();
        await AddNewWatcherAsync("test-service-2", _testServiceFolder2.FullName);
        await Task.Delay(500); // wait a short moment for the service to create the watcher

        await File.WriteAllBytesAsync(Path.Combine(_testServiceFolder2!.FullName, "App_Offline.htm"), []);

        CancellationTokenSource stopServiceCalled = new();
        _serviceControllerMock.Setup(x => x.StopService(It.IsAny<string>())).Callback(stopServiceCalled.Cancel);

        try
        {
            // wait for the background job to trigger the stop of the service
            await Task.Delay(1000, stopServiceCalled.Token); // wait for stop to be called, or up to 1s
        }
        catch (TaskCanceledException) { }
        _serviceControllerMock.Verify(x => x.StopService("test-service-2"), Times.Once());
        _serviceControllerMock.VerifyNoOtherCalls();

        stoppingTokenSource.Cancel();
        await job.StopAsync(stoppingTokenSource.Token);
    }

    private async Task AddNewWatcherAsync(string serviceName, string path)
    {
        await using var serviceScope = _serviceProvider!.CreateAsyncScope();
        var repo = serviceScope.ServiceProvider.GetRequiredService<IServiceOfflineWatcherRepository>();
        await repo.AddAsync(serviceName, path, null);
    }

    [TestCleanup]
    public void Dispose()
    {
        Console.WriteLine($"Cleaning up test service dir: [{_testServiceFolder}]");
        if (_testServiceFolder != null && _testServiceFolder.Exists)
            _testServiceFolder.Delete(true);
        if (_testServiceFolder2 != null && _testServiceFolder2.Exists)
            _testServiceFolder2.Delete(true);
    }
}
