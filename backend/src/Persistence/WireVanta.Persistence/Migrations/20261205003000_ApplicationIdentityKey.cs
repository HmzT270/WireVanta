using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace WireVanta.Persistence.Migrations;

[DbContext(typeof(StoreDbContext))]
[Migration("20261205003000_ApplicationIdentityKey")]
public sealed class ApplicationIdentityKey : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ApplicationIdentityKeys",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false),
                Key = table.Column<byte[]>(type: "BLOB", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ApplicationIdentityKeys", row => row.Id);
                table.CheckConstraint("CK_ApplicationIdentityKeys_Singleton", "Id = 1 AND length(Key) = 32");
            });
    }

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropTable("ApplicationIdentityKeys");
}
