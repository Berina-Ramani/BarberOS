using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BarberOS.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class MultiBranchOrganizations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CompanyId",
                table: "Organizations",
                type: "uuid",
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE "Organizations"
                SET "CompanyId" = "Id";
                """);

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                table: "Organizations",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Organizations_CompanyId",
                table: "Organizations",
                column: "CompanyId");

            migrationBuilder.AddForeignKey(
                name: "FK_Organizations_Organizations_CompanyId",
                table: "Organizations",
                column: "CompanyId",
                principalTable: "Organizations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Organizations_Organizations_CompanyId",
                table: "Organizations");

            migrationBuilder.DropIndex(
                name: "IX_Organizations_CompanyId",
                table: "Organizations");

            migrationBuilder.DropColumn(
                name: "CompanyId",
                table: "Organizations");
        }
    }
}
