using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BarberOS.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class RecordPromotionDiscounts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "DiscountAmount",
                table: "Sales",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<Guid>(
                name: "PromotionId",
                table: "Sales",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_Promotions_OrganizationId_Id",
                table: "Promotions",
                columns: new[] { "OrganizationId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_Sales_OrganizationId_PromotionId",
                table: "Sales",
                columns: new[] { "OrganizationId", "PromotionId" });

            migrationBuilder.AddForeignKey(
                name: "FK_Sales_Promotions_OrganizationId_PromotionId",
                table: "Sales",
                columns: new[] { "OrganizationId", "PromotionId" },
                principalTable: "Promotions",
                principalColumns: new[] { "OrganizationId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Sales_Promotions_OrganizationId_PromotionId",
                table: "Sales");

            migrationBuilder.DropIndex(
                name: "IX_Sales_OrganizationId_PromotionId",
                table: "Sales");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_Promotions_OrganizationId_Id",
                table: "Promotions");

            migrationBuilder.DropColumn(
                name: "DiscountAmount",
                table: "Sales");

            migrationBuilder.DropColumn(
                name: "PromotionId",
                table: "Sales");
        }
    }
}
