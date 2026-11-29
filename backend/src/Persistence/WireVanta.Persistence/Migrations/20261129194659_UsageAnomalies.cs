using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WireVanta.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class UsageAnomalies : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "UsageAnomalies",
                columns: table => new
                {
                    Id = table.Column<string>(type: "TEXT", nullable: false),
                    AdapterId = table.Column<string>(type: "TEXT", nullable: false),
                    AdapterName = table.Column<string>(type: "TEXT", nullable: false),
                    StartUtcMs = table.Column<long>(type: "INTEGER", nullable: false),
                    MeasuredBytes = table.Column<long>(type: "INTEGER", nullable: false),
                    AverageBytes = table.Column<double>(type: "REAL", nullable: false),
                    StandardDeviationBytes = table.Column<double>(type: "REAL", nullable: false),
                    BaselineMinutes = table.Column<int>(type: "INTEGER", nullable: false),
                    Score = table.Column<double>(type: "REAL", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UsageAnomalies", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AnomalyFeedback",
                columns: table => new
                {
                    RequesterSid = table.Column<string>(type: "TEXT", nullable: false),
                    Id = table.Column<string>(type: "TEXT", nullable: false),
                    RecordedUtcMs = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AnomalyFeedback", x => new { x.RequesterSid, x.Id });
                    table.ForeignKey(
                        name: "FK_AnomalyFeedback_UsageAnomalies_Id",
                        column: x => x.Id,
                        principalTable: "UsageAnomalies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AnomalyFeedback_Id",
                table: "AnomalyFeedback",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_UsageAnomalies_StartUtcMs",
                table: "UsageAnomalies",
                column: "StartUtcMs");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AnomalyFeedback");

            migrationBuilder.DropTable(
                name: "UsageAnomalies");
        }
    }
}
