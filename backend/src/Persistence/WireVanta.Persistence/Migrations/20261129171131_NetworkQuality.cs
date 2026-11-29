using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WireVanta.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class NetworkQuality : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DeviceSightings",
                columns: table => new
                {
                    Id = table.Column<string>(type: "TEXT", nullable: false),
                    FirstSeenUtcMs = table.Column<long>(type: "INTEGER", nullable: false),
                    LastSeenUtcMs = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DeviceSightings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Outages",
                columns: table => new
                {
                    OpenedUtcMs = table.Column<long>(type: "INTEGER", nullable: false),
                    AdapterId = table.Column<string>(type: "TEXT", nullable: false),
                    ClosedUtcMs = table.Column<long>(type: "INTEGER", nullable: true),
                    CloseReason = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Outages", x => new { x.OpenedUtcMs, x.AdapterId });
                });

            migrationBuilder.CreateTable(
                name: "QualitySamples",
                columns: table => new
                {
                    ObservedUtcMs = table.Column<long>(type: "INTEGER", nullable: false),
                    AdapterId = table.Column<string>(type: "TEXT", nullable: false),
                    RoundTripMs = table.Column<double>(type: "REAL", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QualitySamples", x => new { x.ObservedUtcMs, x.AdapterId });
                });

            migrationBuilder.CreateIndex(
                name: "IX_DeviceSightings_LastSeenUtcMs",
                table: "DeviceSightings",
                column: "LastSeenUtcMs");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DeviceSightings");

            migrationBuilder.DropTable(
                name: "Outages");

            migrationBuilder.DropTable(
                name: "QualitySamples");
        }
    }
}
