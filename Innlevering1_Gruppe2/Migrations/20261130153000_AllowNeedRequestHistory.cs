using Reachout.DataAccess;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Reachout.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261130153000_AllowNeedRequestHistory")]
public partial class AllowNeedRequestHistory : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(name: "IX_ResourceMatch_resource_need_id", table: "ResourceMatch");
        migrationBuilder.CreateIndex(name: "IX_ResourceMatch_resource_need_id", table: "ResourceMatch", column: "resource_need_id");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(name: "IX_ResourceMatch_resource_need_id", table: "ResourceMatch");
        migrationBuilder.CreateIndex(name: "IX_ResourceMatch_resource_need_id", table: "ResourceMatch", column: "resource_need_id", unique: true);
    }
}
