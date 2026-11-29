using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WireVanta.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialStore : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MachineSettings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false),
                    CaptureEnabled = table.Column<bool>(type: "INTEGER", nullable: false),
                    RetentionDays = table.Column<int>(type: "INTEGER", nullable: false),
                    Revision = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MachineSettings", x => x.Id);
                    table.CheckConstraint("CK_MachineSettings_Singleton", "Id = 1 AND RetentionDays BETWEEN 1 AND 400 AND Revision >= 0");
                });

            migrationBuilder.CreateTable(
                name: "MaintenanceState",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false),
                    LastBackupUtcMs = table.Column<long>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MaintenanceState", x => x.Id);
                    table.CheckConstraint("CK_MaintenanceState_Singleton", "Id = 1");
                });

            migrationBuilder.CreateTable(
                name: "UserSettings",
                columns: table => new
                {
                    Sid = table.Column<string>(type: "TEXT", maxLength: 184, nullable: false),
                    Locale = table.Column<string>(type: "TEXT", maxLength: 8, nullable: false),
                    Theme = table.Column<string>(type: "TEXT", maxLength: 8, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserSettings", x => x.Sid);
                });

            migrationBuilder.InsertData(
                table: "MachineSettings",
                columns: new[] { "Id", "CaptureEnabled", "RetentionDays", "Revision" },
                values: new object[] { 1, true, 30, 0L });

            migrationBuilder.InsertData(
                table: "MaintenanceState",
                columns: new[] { "Id", "LastBackupUtcMs" },
                values: new object[] { 1, null });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MachineSettings");

            migrationBuilder.DropTable(
                name: "MaintenanceState");

            migrationBuilder.DropTable(
                name: "UserSettings");
        }
    }
}
