using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmallSqliteKit.Service.Models;

public class ServiceOfflineWatcher
{
    [Key, Required, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int ServiceOfflineWatcherId { get; set; }

    [Required]
    public required string ApplicationPath { get; set; }

    [Required]
    public required string ServiceName { get; set; }

    public string? LogFile { get; set; }
}
