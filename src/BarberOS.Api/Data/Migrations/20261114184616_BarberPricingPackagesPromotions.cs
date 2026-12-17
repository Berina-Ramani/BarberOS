using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BarberOS.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class BarberPricingPackagesPromotions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "BarberServicePrices",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ServiceId = table.Column<Guid>(type: "uuid", nullable: false),
                    BarberId = table.Column<Guid>(type: "uuid", nullable: false),
                    Price = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BarberServicePrices", x => new { x.OrganizationId, x.ServiceId, x.BarberId });
                    table.ForeignKey(
                        name: "FK_BarberServicePrices_Barbers_OrganizationId_BarberId",
                        columns: x => new { x.OrganizationId, x.BarberId },
                        principalTable: "Barbers",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_BarberServicePrices_Services_OrganizationId_ServiceId",
                        columns: x => new { x.OrganizationId, x.ServiceId },
                        principalTable: "Services",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Promotions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ServiceId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    DiscountType = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    DiscountValue = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    StartsAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EndsAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Promotions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Promotions_Services_OrganizationId_ServiceId",
                        columns: x => new { x.OrganizationId, x.ServiceId },
                        principalTable: "Services",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ServicePackages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Price = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ServicePackages", x => x.Id);
                    table.UniqueConstraint("AK_ServicePackages_OrganizationId_Id", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_ServicePackages_Organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "Organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ServicePackageItems",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    PackageId = table.Column<Guid>(type: "uuid", nullable: false),
                    ServiceId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ServicePackageItems", x => new { x.OrganizationId, x.PackageId, x.ServiceId });
                    table.ForeignKey(
                        name: "FK_ServicePackageItems_ServicePackages_OrganizationId_PackageId",
                        columns: x => new { x.OrganizationId, x.PackageId },
                        principalTable: "ServicePackages",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ServicePackageItems_Services_OrganizationId_ServiceId",
                        columns: x => new { x.OrganizationId, x.ServiceId },
                        principalTable: "Services",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BarberServicePrices_OrganizationId",
                table: "BarberServicePrices",
                column: "OrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_BarberServicePrices_OrganizationId_BarberId",
                table: "BarberServicePrices",
                columns: new[] { "OrganizationId", "BarberId" });

            migrationBuilder.CreateIndex(
                name: "IX_Promotions_OrganizationId",
                table: "Promotions",
                column: "OrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_Promotions_OrganizationId_ServiceId_StartsAtUtc_EndsAtUtc",
                table: "Promotions",
                columns: new[] { "OrganizationId", "ServiceId", "StartsAtUtc", "EndsAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ServicePackageItems_OrganizationId",
                table: "ServicePackageItems",
                column: "OrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_ServicePackageItems_OrganizationId_ServiceId",
                table: "ServicePackageItems",
                columns: new[] { "OrganizationId", "ServiceId" });

            migrationBuilder.CreateIndex(
                name: "IX_ServicePackages_OrganizationId",
                table: "ServicePackages",
                column: "OrganizationId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BarberServicePrices");

            migrationBuilder.DropTable(
                name: "Promotions");

            migrationBuilder.DropTable(
                name: "ServicePackageItems");

            migrationBuilder.DropTable(
                name: "ServicePackages");
        }
    }
}
