using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WireVanta.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class DiagnosticsAndNotifications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DiagnosticRuns",
                columns: table => new
                {
                    Id = table.Column<string>(type: "TEXT", nullable: false),
                    RequesterSid = table.Column<string>(type: "TEXT", nullable: false),
                    ObservedUtcMs = table.Column<long>(type: "INTEGER", nullable: false),
                    Adapter = table.Column<string>(type: "TEXT", nullable: false),
                    Gateway = table.Column<string>(type: "TEXT", nullable: false),
                    Dns = table.Column<string>(type: "TEXT", nullable: false),
                    RoundTripMs = table.Column<long>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DiagnosticRuns", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "NotificationReads",
                columns: table => new
                {
                    RequesterSid = table.Column<string>(type: "TEXT", nullable: false),
                    Id = table.Column<string>(type: "TEXT", nullable: false),
                    ReadUtcMs = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NotificationReads", x => new { x.RequesterSid, x.Id });
                });

            migrationBuilder.CreateIndex(
                name: "IX_DiagnosticRuns_RequesterSid_ObservedUtcMs",
                table: "DiagnosticRuns",
                columns: new[] { "RequesterSid", "ObservedUtcMs" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DiagnosticRuns");

            migrationBuilder.DropTable(
                name: "NotificationReads");
        }
    }
}
