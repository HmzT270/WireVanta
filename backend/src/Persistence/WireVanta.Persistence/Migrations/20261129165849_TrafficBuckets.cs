using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WireVanta.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TrafficBuckets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "UsageBuckets",
                columns: table => new
                {
                    BucketStartUtcMs = table.Column<long>(type: "INTEGER", nullable: false),
                    Category = table.Column<string>(type: "TEXT", nullable: false),
                    Key = table.Column<string>(type: "TEXT", nullable: false),
                    Label = table.Column<string>(type: "TEXT", nullable: false),
                    Download = table.Column<long>(type: "INTEGER", nullable: false),
                    Upload = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UsageBuckets", x => new { x.Category, x.Key, x.BucketStartUtcMs });
                });

            migrationBuilder.CreateIndex(
                name: "IX_UsageBuckets_BucketStartUtcMs",
                table: "UsageBuckets",
                column: "BucketStartUtcMs");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "UsageBuckets");
        }
    }
}
