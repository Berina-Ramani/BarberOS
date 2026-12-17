using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BarberOS.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddSaleRefunds : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsRefunded",
                table: "Sales",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "RefundedAtUtc",
                table: "Sales",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_Sales_OrganizationId_Id",
                table: "Sales",
                columns: new[] { "OrganizationId", "Id" });

            migrationBuilder.CreateTable(
                name: "SaleRefunds",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    SaleId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProcessedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CashRegisterSessionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SaleRefunds", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SaleRefunds_CashRegisterSessions_OrganizationId_CashRegiste~",
                        columns: x => new { x.OrganizationId, x.CashRegisterSessionId },
                        principalTable: "CashRegisterSessions",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SaleRefunds_Sales_OrganizationId_SaleId",
                        columns: x => new { x.OrganizationId, x.SaleId },
                        principalTable: "Sales",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SaleRefunds_OrganizationId",
                table: "SaleRefunds",
                column: "OrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_SaleRefunds_OrganizationId_CashRegisterSessionId",
                table: "SaleRefunds",
                columns: new[] { "OrganizationId", "CashRegisterSessionId" });

            migrationBuilder.CreateIndex(
                name: "IX_SaleRefunds_OrganizationId_CreatedAtUtc",
                table: "SaleRefunds",
                columns: new[] { "OrganizationId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_SaleRefunds_OrganizationId_SaleId",
                table: "SaleRefunds",
                columns: new[] { "OrganizationId", "SaleId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SaleRefunds");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_Sales_OrganizationId_Id",
                table: "Sales");

            migrationBuilder.DropColumn(
                name: "IsRefunded",
                table: "Sales");

            migrationBuilder.DropColumn(
                name: "RefundedAtUtc",
                table: "Sales");
        }
    }
}
