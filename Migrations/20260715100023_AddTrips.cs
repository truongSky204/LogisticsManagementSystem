using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TransportLogisticsManagement.Migrations
{
    /// <inheritdoc />
    public partial class AddTrips : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Trips",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TripCode = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    TransportOrderId = table.Column<int>(type: "int", nullable: false),
                    VehicleId = table.Column<int>(type: "int", nullable: false),
                    DriverId = table.Column<int>(type: "int", nullable: false),
                    TransportRouteId = table.Column<int>(type: "int", nullable: false),
                    StartedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    EndedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Trips", x => x.Id);
                    table.CheckConstraint("CK_Trips_TimeRange", "[EndedAt] IS NULL OR ([StartedAt] IS NOT NULL AND [EndedAt] >= [StartedAt])");
                    table.ForeignKey(
                        name: "FK_Trips_Drivers_DriverId",
                        column: x => x.DriverId,
                        principalTable: "Drivers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Trips_Routes_TransportRouteId",
                        column: x => x.TransportRouteId,
                        principalTable: "Routes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Trips_TransportOrders_TransportOrderId",
                        column: x => x.TransportOrderId,
                        principalTable: "TransportOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Trips_Vehicles_VehicleId",
                        column: x => x.VehicleId,
                        principalTable: "Vehicles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Trips_Status_CreatedAt",
                table: "Trips",
                columns: new[] { "Status", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Trips_TransportRouteId",
                table: "Trips",
                column: "TransportRouteId");

            migrationBuilder.CreateIndex(
                name: "UX_Trips_ActiveDriver",
                table: "Trips",
                column: "DriverId",
                unique: true,
                filter: "[IsDeleted] = 0 AND [Status] <> N'Completed' AND [Status] <> N'Cancelled'");

            migrationBuilder.CreateIndex(
                name: "UX_Trips_ActiveTransportOrder",
                table: "Trips",
                column: "TransportOrderId",
                unique: true,
                filter: "[IsDeleted] = 0 AND [Status] <> N'Cancelled'");

            migrationBuilder.CreateIndex(
                name: "UX_Trips_ActiveVehicle",
                table: "Trips",
                column: "VehicleId",
                unique: true,
                filter: "[IsDeleted] = 0 AND [Status] <> N'Completed' AND [Status] <> N'Cancelled'");

            migrationBuilder.CreateIndex(
                name: "UX_Trips_TripCode",
                table: "Trips",
                column: "TripCode",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Trips");
        }
    }
}
