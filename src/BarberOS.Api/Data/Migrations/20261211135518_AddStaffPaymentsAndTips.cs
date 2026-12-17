using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BarberOS.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddStaffPaymentsAndTips : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "TipAmount",
                table: "Sales",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<Guid>(
                name: "TipBarberId",
                table: "Sales",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "StaffPayments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    BarberId = table.Column<Guid>(type: "uuid", nullable: false),
                    CashRegisterSessionId = table.Column<Guid>(type: "uuid", nullable: true),
                    PaidByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    PaymentMethod = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    Notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StaffPayments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StaffPayments_Barbers_OrganizationId_BarberId",
                        columns: x => new { x.OrganizationId, x.BarberId },
                        principalTable: "Barbers",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Sales_OrganizationId_TipBarberId",
                table: "Sales",
                columns: new[] { "OrganizationId", "TipBarberId" });

            migrationBuilder.CreateIndex(
                name: "IX_StaffPayments_OrganizationId",
                table: "StaffPayments",
                column: "OrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_StaffPayments_OrganizationId_BarberId",
                table: "StaffPayments",
                columns: new[] { "OrganizationId", "BarberId" });

            migrationBuilder.CreateIndex(
                name: "IX_StaffPayments_OrganizationId_CreatedAtUtc",
                table: "StaffPayments",
                columns: new[] { "OrganizationId", "CreatedAtUtc" });

            migrationBuilder.AddForeignKey(
                name: "FK_Sales_Barbers_OrganizationId_TipBarberId",
                table: "Sales",
                columns: new[] { "OrganizationId", "TipBarberId" },
                principalTable: "Barbers",
                principalColumns: new[] { "OrganizationId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Sales_Barbers_OrganizationId_TipBarberId",
                table: "Sales");

            migrationBuilder.DropTable(
                name: "StaffPayments");

            migrationBuilder.DropIndex(
                name: "IX_Sales_OrganizationId_TipBarberId",
                table: "Sales");

            migrationBuilder.DropColumn(
                name: "TipAmount",
                table: "Sales");

            migrationBuilder.DropColumn(
                name: "TipBarberId",
                table: "Sales");
        }
    }
}
