using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BarberOS.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class SellServicePackages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "PackageId",
                table: "Sales",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Sales_OrganizationId_PackageId",
                table: "Sales",
                columns: new[] { "OrganizationId", "PackageId" });

            migrationBuilder.AddForeignKey(
                name: "FK_Sales_ServicePackages_OrganizationId_PackageId",
                table: "Sales",
                columns: new[] { "OrganizationId", "PackageId" },
                principalTable: "ServicePackages",
                principalColumns: new[] { "OrganizationId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Sales_ServicePackages_OrganizationId_PackageId",
                table: "Sales");

            migrationBuilder.DropIndex(
                name: "IX_Sales_OrganizationId_PackageId",
                table: "Sales");

            migrationBuilder.DropColumn(
                name: "PackageId",
                table: "Sales");
        }
    }
}
