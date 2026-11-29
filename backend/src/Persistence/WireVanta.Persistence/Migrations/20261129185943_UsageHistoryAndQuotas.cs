using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WireVanta.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class UsageHistoryAndQuotas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "QuotaPeriods",
                columns: table => new
                {
                    RequesterSid = table.Column<string>(type: "TEXT", nullable: false),
                    Revision = table.Column<long>(type: "INTEGER", nullable: false),
                    StartUtcMs = table.Column<long>(type: "INTEGER", nullable: false),
                    EndUtcMs = table.Column<long>(type: "INTEGER", nullable: false),
                    LimitBytes = table.Column<long>(type: "INTEGER", nullable: false),
                    TimeZone = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuotaPeriods", x => new { x.RequesterSid, x.Revision, x.StartUtcMs });
                });

            migrationBuilder.CreateTable(
                name: "QuotaPolicies",
                columns: table => new
                {
                    RequesterSid = table.Column<string>(type: "TEXT", nullable: false),
                    AdapterId = table.Column<string>(type: "TEXT", nullable: false),
                    LimitBytes = table.Column<long>(type: "INTEGER", nullable: false),
                    Schedule = table.Column<string>(type: "TEXT", nullable: false),
                    BillDay = table.Column<int>(type: "INTEGER", nullable: false),
                    TimeZone = table.Column<string>(type: "TEXT", nullable: false),
                    CustomStartUtcMs = table.Column<long>(type: "INTEGER", nullable: false),
                    CustomEndUtcMs = table.Column<long>(type: "INTEGER", nullable: false),
                    Revision = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuotaPolicies", x => x.RequesterSid);
                });

            migrationBuilder.CreateTable(
                name: "QuotaThresholds",
                columns: table => new
                {
                    RequesterSid = table.Column<string>(type: "TEXT", nullable: false),
                    Revision = table.Column<long>(type: "INTEGER", nullable: false),
                    PeriodStartUtcMs = table.Column<long>(type: "INTEGER", nullable: false),
                    Percent = table.Column<int>(type: "INTEGER", nullable: false),
                    AdapterId = table.Column<string>(type: "TEXT", nullable: false),
                    ObservedUtcMs = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuotaThresholds", x => new { x.RequesterSid, x.Revision, x.PeriodStartUtcMs, x.Percent });
                });

            migrationBuilder.CreateTable(
                name: "UsageRollups",
                columns: table => new
                {
                    Category = table.Column<string>(type: "TEXT", nullable: false),
                    Key = table.Column<string>(type: "TEXT", nullable: false),
                    BucketStartUtcMs = table.Column<long>(type: "INTEGER", nullable: false),
                    Label = table.Column<string>(type: "TEXT", nullable: false),
                    Download = table.Column<long>(type: "INTEGER", nullable: false),
                    Upload = table.Column<long>(type: "INTEGER", nullable: false),
                    RecordedMinutes = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UsageRollups", x => new { x.Category, x.Key, x.BucketStartUtcMs });
                });

            migrationBuilder.CreateIndex(
                name: "IX_UsageRollups_BucketStartUtcMs",
                table: "UsageRollups",
                column: "BucketStartUtcMs");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "QuotaPeriods");

            migrationBuilder.DropTable(
                name: "QuotaPolicies");

            migrationBuilder.DropTable(
                name: "QuotaThresholds");

            migrationBuilder.DropTable(
                name: "UsageRollups");
        }
    }
}
