using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BarberOS.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AppointmentWaitlist : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AppointmentWaitlistEntries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    ServiceId = table.Column<Guid>(type: "uuid", nullable: false),
                    BarberId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppointmentWaitlistEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AppointmentWaitlistEntries_Barbers_OrganizationId_BarberId",
                        columns: x => new { x.OrganizationId, x.BarberId },
                        principalTable: "Barbers",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AppointmentWaitlistEntries_Customers_OrganizationId_Custome~",
                        columns: x => new { x.OrganizationId, x.CustomerId },
                        principalTable: "Customers",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AppointmentWaitlistEntries_Services_OrganizationId_ServiceId",
                        columns: x => new { x.OrganizationId, x.ServiceId },
                        principalTable: "Services",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AppointmentWaitlistEntries_OrganizationId",
                table: "AppointmentWaitlistEntries",
                column: "OrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_AppointmentWaitlistEntries_OrganizationId_BarberId",
                table: "AppointmentWaitlistEntries",
                columns: new[] { "OrganizationId", "BarberId" });

            migrationBuilder.CreateIndex(
                name: "IX_AppointmentWaitlistEntries_OrganizationId_CreatedAtUtc",
                table: "AppointmentWaitlistEntries",
                columns: new[] { "OrganizationId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_AppointmentWaitlistEntries_OrganizationId_CustomerId",
                table: "AppointmentWaitlistEntries",
                columns: new[] { "OrganizationId", "CustomerId" });

            migrationBuilder.CreateIndex(
                name: "IX_AppointmentWaitlistEntries_OrganizationId_ServiceId",
                table: "AppointmentWaitlistEntries",
                columns: new[] { "OrganizationId", "ServiceId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AppointmentWaitlistEntries");
        }
    }
}
