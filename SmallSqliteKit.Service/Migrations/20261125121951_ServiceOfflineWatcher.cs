using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmallSqliteKit.Service.Migrations;

/// <inheritdoc />
public partial class _20261125121951_ServiceOfflineWatcher : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ServiceOfflineWatchers",
            columns: table => new
            {
                ServiceOfflineWatcherId = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                ApplicationPath = table.Column<string>(type: "TEXT", nullable: false),
                ServiceName = table.Column<string>(type: "TEXT", nullable: false),
                LogFile = table.Column<string>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ServiceOfflineWatchers", x => x.ServiceOfflineWatcherId);
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ServiceOfflineWatchers");
    }
}
