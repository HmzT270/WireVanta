using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WireVanta.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FirewallAudit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FirewallAudits",
                columns: table => new
                {
                    OperationId = table.Column<string>(type: "TEXT", nullable: false),
                    RequesterSid = table.Column<string>(type: "TEXT", nullable: false),
                    ApproverSid = table.Column<string>(type: "TEXT", nullable: false),
                    SessionId = table.Column<uint>(type: "INTEGER", nullable: false),
                    Target = table.Column<Guid>(type: "TEXT", nullable: false),
                    RequestedEnabled = table.Column<bool>(type: "INTEGER", nullable: false),
                    OriginalEnabled = table.Column<bool>(type: "INTEGER", nullable: false),
                    OriginalExists = table.Column<bool>(type: "INTEGER", nullable: false),
                    CreatedUtcMs = table.Column<long>(type: "INTEGER", nullable: false),
                    Outcome = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FirewallAudits", x => x.OperationId);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FirewallAudits_Target",
                table: "FirewallAudits",
                column: "Target");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FirewallAudits");
        }
    }
}
