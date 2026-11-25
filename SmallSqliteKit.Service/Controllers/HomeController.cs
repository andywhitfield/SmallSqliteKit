using Microsoft.AspNetCore.Mvc;
using SmallSqliteKit.Service.Data;
using SmallSqliteKit.Service.Models;
using SmallSqliteKit.Service.Services;
using SmallSqliteKit.Service.ViewModels;

namespace SmallSqliteKit.Service.Controllers;

public class HomeController(
    ILogger<HomeController> logger,
    IConfigRepository configRepository,
    IDatabaseBackupRepository databaseBackupRepository,
    IBackupFilePurger backupFilePurger,
    IBackupAuditRepository backupAuditRepository,
    IServiceOfflineWatcherRepository serviceOfflineWatcherRepository)
    : Controller
{
    public async Task<ActionResult> Index([FromQuery] int? update = null, int? updateServiceOfflineWatcherId = null)
    {
        var (dropboxAccessToken, dropboxRefreshToken) = await configRepository.GetDropboxTokensAsync();
        return View(new HomeViewModel
        {
            IsLinkedToDropbox = !string.IsNullOrEmpty(dropboxAccessToken) && !string.IsNullOrEmpty(dropboxRefreshToken),
            BackupPath = await configRepository.GetBackupPathAsync(),
            DatabaseBackups = await databaseBackupRepository.GetAllAsync(),
            AuditEvents = await backupAuditRepository.GetAuditEventsAsync(20),
            ServiceOfflineWatchers = await serviceOfflineWatcherRepository.GetAllAsync(),
            EditingBackupId = update,
            EditingServiceOfflineWatcherId = updateServiceOfflineWatcherId
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<ActionResult> Configure([FromForm] string backupPath)
    {
        logger.LogInformation("Updating backup path to: [{BackupPath}]", backupPath);
        await configRepository.SetBackupPathAsync(backupPath);
        return Redirect("~/");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<ActionResult> DbConfigs([FromForm] AddOrDeleteDbConfig addOrDeleteDbConfig)
    {
        if (!string.IsNullOrEmpty(addOrDeleteDbConfig.Add) && addOrDeleteDbConfig.NewDatabaseModel != null)
        {
            logger.LogInformation("Adding db to backup: {DatabasePath}", addOrDeleteDbConfig.NewDatabaseModel.DatabasePath);
            await databaseBackupRepository.AddAsync(
                addOrDeleteDbConfig.NewDatabaseModel.DatabasePath,
                addOrDeleteDbConfig.NewDatabaseModel.BackupFrequency,
                addOrDeleteDbConfig.NewDatabaseModel.UploadToDropbox,
                addOrDeleteDbConfig.NewDatabaseModel.UploadToDropboxFrequency
            );
        }

        if (addOrDeleteDbConfig.Delete.HasValue)
        {
            logger.LogInformation("Deleting db backup id: {Delete}", addOrDeleteDbConfig.Delete);
            var dbToDelete = await databaseBackupRepository.GetAsync(addOrDeleteDbConfig.Delete.Value);
            if (dbToDelete != null)
            {
                await databaseBackupRepository.DeleteAsync(dbToDelete);
                backupFilePurger.PurgeBackups(
                    new DirectoryInfo(await configRepository.GetBackupPathAsync()), 0, dbToDelete);
            }
        }

        if (addOrDeleteDbConfig.Update.HasValue)
        {
            logger.LogInformation("Updating db backup id: {Update}", addOrDeleteDbConfig.Update);
            return Redirect($"~/?update={addOrDeleteDbConfig.Update}");
        }

        if (addOrDeleteDbConfig.SaveUpdate.HasValue)
        {
            logger.LogInformation("Saving changes to db backup id: {SaveUpdate}", addOrDeleteDbConfig.SaveUpdate);
            var dbToUpdate = await databaseBackupRepository.GetAsync(addOrDeleteDbConfig.SaveUpdate.Value);
            if (dbToUpdate != null && addOrDeleteDbConfig.NewDatabaseModel != null)
            {
                dbToUpdate.DatabasePath = addOrDeleteDbConfig.NewDatabaseModel.DatabasePath;
                dbToUpdate.BackupFrequency = addOrDeleteDbConfig.NewDatabaseModel.BackupFrequency;
                dbToUpdate.UploadToDropbox = addOrDeleteDbConfig.NewDatabaseModel.UploadToDropbox;
                dbToUpdate.UploadToDropboxFrequency = addOrDeleteDbConfig.NewDatabaseModel.UploadToDropboxFrequency;
                dbToUpdate.Optimize = addOrDeleteDbConfig.NewDatabaseModel.Optimize;
                dbToUpdate.OptimizeFrequency = addOrDeleteDbConfig.NewDatabaseModel.OptimizeFrequency;
                dbToUpdate.Vacuum = addOrDeleteDbConfig.NewDatabaseModel.Vacuum;
                dbToUpdate.VacuumFrequency = addOrDeleteDbConfig.NewDatabaseModel.VacuumFrequency;
                await databaseBackupRepository.UpdateAsync(dbToUpdate);
            }
        }

        return Redirect("~/");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<ActionResult> ServiceOffline([FromForm] AddOrDeleteServiceOfflineWatcher addOrDeleteServiceOfflineWatcher)
    {
        if (!string.IsNullOrEmpty(addOrDeleteServiceOfflineWatcher.Add) && addOrDeleteServiceOfflineWatcher.NewServiceOfflineWatcherModel != null)
        {
            logger.LogInformation("Adding service offline watcher: {ServiceName} Path: {Path}", addOrDeleteServiceOfflineWatcher.NewServiceOfflineWatcherModel.ServiceName, addOrDeleteServiceOfflineWatcher.NewServiceOfflineWatcherModel.ApplicationPath);
            await serviceOfflineWatcherRepository.AddAsync(
                addOrDeleteServiceOfflineWatcher.NewServiceOfflineWatcherModel.ServiceName,
                addOrDeleteServiceOfflineWatcher.NewServiceOfflineWatcherModel.ApplicationPath,
                addOrDeleteServiceOfflineWatcher.NewServiceOfflineWatcherModel.LogFile
            );
        }

        if (addOrDeleteServiceOfflineWatcher.Delete.HasValue)
        {
            logger.LogInformation("Deleting service offline watcher id: {Delete}", addOrDeleteServiceOfflineWatcher.Delete);
            var dbToDelete = await serviceOfflineWatcherRepository.GetAsync(addOrDeleteServiceOfflineWatcher.Delete.Value);
            if (dbToDelete != null)
                await serviceOfflineWatcherRepository.DeleteAsync(dbToDelete);
        }

        if (addOrDeleteServiceOfflineWatcher.Update.HasValue)
        {
            logger.LogInformation("Updating service offline watcher id: {Update}", addOrDeleteServiceOfflineWatcher.Update);
            return Redirect($"~/?updateServiceOfflineWatcherId={addOrDeleteServiceOfflineWatcher.Update}");
        }

        if (addOrDeleteServiceOfflineWatcher.SaveUpdate.HasValue)
        {
            logger.LogInformation("Saving changes to service offline watcher id: {SaveUpdate}", addOrDeleteServiceOfflineWatcher.SaveUpdate);
            var serviceOfflineWatcherToUpdate = await serviceOfflineWatcherRepository.GetAsync(addOrDeleteServiceOfflineWatcher.SaveUpdate.Value);
            if (serviceOfflineWatcherToUpdate != null && addOrDeleteServiceOfflineWatcher.NewServiceOfflineWatcherModel != null)
            {
                serviceOfflineWatcherToUpdate.ServiceName = addOrDeleteServiceOfflineWatcher.NewServiceOfflineWatcherModel.ServiceName;
                serviceOfflineWatcherToUpdate.ApplicationPath = addOrDeleteServiceOfflineWatcher.NewServiceOfflineWatcherModel.ApplicationPath;
                serviceOfflineWatcherToUpdate.LogFile = addOrDeleteServiceOfflineWatcher.NewServiceOfflineWatcherModel.LogFile;
                await serviceOfflineWatcherRepository.UpdateAsync(serviceOfflineWatcherToUpdate);
            }
        }

        return Redirect("~/");
    }
}