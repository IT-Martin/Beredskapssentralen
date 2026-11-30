using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Reachout.DataAccess;

namespace Reachout.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261130000000_RenameNeedStatus")]
public partial class RenameNeedStatus : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("UPDATE `ResourceNeed` SET `status` = 'Vurderes' WHERE `status` = 'Vurdert'");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("UPDATE `ResourceNeed` SET `status` = 'Vurdert' WHERE `status` = 'Vurderes'");
    }
}
