using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Infrastructure;
using ReturnDesk.Infrastructure.Persistence;
#nullable disable
namespace ReturnDesk.Infrastructure.Persistence.Migrations;
[DbContext(typeof(ReturnDeskDbContext))]
[Migration("20261219135603_AddOrderCustomerUserId")]
public partial class AddOrderCustomerUserId : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.AddColumn<string>(name: "CustomerUserId", table: "Orders", type: "TEXT", maxLength: 450, nullable: true);
    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropColumn(name: "CustomerUserId", table: "Orders");
}
