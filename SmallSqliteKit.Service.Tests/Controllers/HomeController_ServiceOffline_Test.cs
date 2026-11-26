using AutoFixture;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using SmallSqliteKit.Service.Controllers;
using SmallSqliteKit.Service.Data;
using SmallSqliteKit.Service.Models;
using SmallSqliteKit.Service.Services;

namespace SmallSqliteKit.Service.Tests.Controllers;

[TestClass]
public class HomeController_ServiceOffline_Test
{
    private readonly Fixture _fixture = new();

    [TestMethod]
    public async Task When_AddingNewServiceOffline_Should_UpdateRepository()
    {
        Mock<IServiceOfflineWatcherRepository> serviceOfflineWatcherRepository = new();
        HomeController controller = new(Mock.Of<ILogger<HomeController>>(), Mock.Of<IConfigRepository>(),
            Mock.Of<IDatabaseBackupRepository>(), Mock.Of<IBackupFilePurger>(), Mock.Of<IBackupAuditRepository>(),
            serviceOfflineWatcherRepository.Object);

        AddOrDeleteServiceOfflineWatcher request = new()
        {
            Add = "add",
            NewServiceOfflineWatcherModel = _fixture.Create<ServiceOfflineWatcher>()
        };
        var response = await controller.ServiceOffline(request);

        Assert.IsInstanceOfType<RedirectResult>(response);
        var redirect = (RedirectResult)response;
        Assert.AreEqual("~/", redirect.Url);
        Assert.IsFalse(redirect.Permanent);

        serviceOfflineWatcherRepository.Verify(d => d.AddAsync(request.NewServiceOfflineWatcherModel.ServiceName,
            request.NewServiceOfflineWatcherModel.ApplicationPath, request.NewServiceOfflineWatcherModel.LogFile), Times.Once);
        serviceOfflineWatcherRepository.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task When_DeletingServiceOffline_Should_RemoveFromRepository()
    {
        Mock<IServiceOfflineWatcherRepository> serviceOfflineWatcherRepository = new();
        HomeController controller = new(Mock.Of<ILogger<HomeController>>(), Mock.Of<IConfigRepository>(),
            Mock.Of<IDatabaseBackupRepository>(), Mock.Of<IBackupFilePurger>(), Mock.Of<IBackupAuditRepository>(),
            serviceOfflineWatcherRepository.Object);

        var serviceOfflineWatcher = _fixture
            .Build<ServiceOfflineWatcher>()
            .Create();
        var request = new AddOrDeleteServiceOfflineWatcher { Delete = serviceOfflineWatcher.ServiceOfflineWatcherId };
        serviceOfflineWatcherRepository.Setup(r => r.GetAsync(request.Delete.Value)).ReturnsAsync(serviceOfflineWatcher);

        var response = await controller.ServiceOffline(request);

        Assert.IsInstanceOfType<RedirectResult>(response);
        var redirect = (RedirectResult)response;
        Assert.AreEqual("~/", redirect.Url);
        Assert.IsFalse(redirect.Permanent);

        serviceOfflineWatcherRepository.Verify(d => d.DeleteAsync(serviceOfflineWatcher), Times.Once);
    }
}