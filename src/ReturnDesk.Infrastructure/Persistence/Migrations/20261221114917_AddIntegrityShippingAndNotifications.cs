using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ReturnDesk.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddIntegrityShippingAndNotifications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Category",
                table: "ReturnCases",
                type: "TEXT",
                maxLength: 32,
                nullable: false,
                defaultValue: "Other");

            migrationBuilder.AddColumn<int>(
                name: "Version",
                table: "ReturnCases",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "Notifications",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ReturnCaseId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Sequence = table.Column<int>(type: "INTEGER", nullable: false),
                    At = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Message = table.Column<string>(type: "TEXT", maxLength: 3000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Notifications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Notifications_ReturnCases_ReturnCaseId",
                        column: x => x.ReturnCaseId,
                        principalTable: "ReturnCases",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Refunds",
                columns: table => new
                {
                    OrderItemId = table.Column<Guid>(type: "TEXT", nullable: false),
                    ReturnCaseId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Amount = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    RefundedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Refunds", x => x.OrderItemId);
                    table.ForeignKey(
                        name: "FK_Refunds_OrderItems_OrderItemId",
                        column: x => x.OrderItemId,
                        principalTable: "OrderItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Shipments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ReturnCaseId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Sequence = table.Column<int>(type: "INTEGER", nullable: false),
                    Direction = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                    TrackingNumber = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    Status = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Shipments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Shipments_ReturnCases_ReturnCaseId",
                        column: x => x.ReturnCaseId,
                        principalTable: "ReturnCases",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Daha önce para iadesi yapılmış ürünleri de koruma altına al
            migrationBuilder.Sql("""
                INSERT OR IGNORE INTO "Refunds" ("OrderItemId", "ReturnCaseId", "Amount", "RefundedAt")
                SELECT c."OrderItemId", c."Id", i."PricePaid", c."CreatedAt"
                FROM "ReturnCases" c JOIN "OrderItems" i ON i."Id" = c."OrderItemId"
                WHERE c."Resolution" = 'Refund';
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_ReturnCaseId",
                table: "Notifications",
                column: "ReturnCaseId");

            migrationBuilder.CreateIndex(
                name: "IX_ReturnCases_OneOpenPerItem",
                table: "ReturnCases",
                column: "OrderItemId",
                unique: true,
                filter: "\"Status\" NOT IN ('Resolved', 'Rejected')");

            migrationBuilder.CreateIndex(
                name: "IX_Shipments_ReturnCaseId",
                table: "Shipments",
                column: "ReturnCaseId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Notifications");

            migrationBuilder.DropTable(
                name: "Refunds");

            migrationBuilder.DropTable(
                name: "Shipments");

            migrationBuilder.DropIndex(
                name: "IX_ReturnCases_OneOpenPerItem",
                table: "ReturnCases");

            migrationBuilder.DropColumn(
                name: "Category",
                table: "ReturnCases");

            migrationBuilder.DropColumn(
                name: "Version",
                table: "ReturnCases");
        }
    }
}
