using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Masar.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class UpdateUniqueConstraintsForCarriagesAndSeats : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UQ_Carriage_Seat",
                table: "Seats");

            migrationBuilder.DropIndex(
                name: "UQ_Carriage_Seat_1",
                table: "Seats");

            migrationBuilder.DropIndex(
                name: "UQ_Train_Carriage",
                table: "Carriages");

            migrationBuilder.CreateIndex(
                name: "UQ_Carriage_Seat",
                table: "Seats",
                columns: new[] { "CarriageID", "SeatNumber" },
                unique: true,
                filter: "[IsDelete] = 0");

            migrationBuilder.CreateIndex(
                name: "UQ_Carriage_Seat_1",
                table: "Seats",
                columns: new[] { "CarriageID", "RowNumber", "ColumnNumber" },
                unique: true,
                filter: "[IsDelete] = 0");

            migrationBuilder.CreateIndex(
                name: "UQ_Train_Carriage",
                table: "Carriages",
                columns: new[] { "TrainID", "CarriageNumber" },
                unique: true,
                filter: "[IsDelete] = 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UQ_Carriage_Seat",
                table: "Seats");

            migrationBuilder.DropIndex(
                name: "UQ_Carriage_Seat_1",
                table: "Seats");

            migrationBuilder.DropIndex(
                name: "UQ_Train_Carriage",
                table: "Carriages");

            migrationBuilder.CreateIndex(
                name: "UQ_Carriage_Seat",
                table: "Seats",
                columns: new[] { "CarriageID", "SeatNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_Carriage_Seat_1",
                table: "Seats",
                columns: new[] { "CarriageID", "RowNumber", "ColumnNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_Train_Carriage",
                table: "Carriages",
                columns: new[] { "TrainID", "CarriageNumber" },
                unique: true);
        }
    }
}
