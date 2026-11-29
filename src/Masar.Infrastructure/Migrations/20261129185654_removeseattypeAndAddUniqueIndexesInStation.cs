using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Masar.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class removeseattypeAndAddUniqueIndexesInStation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SeatType",
                table: "Seats")
                .Annotation("Relational:DefaultConstraintName", "DF__Seats__SeatType__45A365D3");

            migrationBuilder.CreateIndex(
                name: "UX_Stations_Governorate_NameAr",
                table: "Stations",
                columns: new[] { "Governorate", "NameAr" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_Stations_Governorate_NameEn",
                table: "Stations",
                columns: new[] { "Governorate", "NameEn" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_Stations_Latitude_Longitude",
                table: "Stations",
                columns: new[] { "Latitude", "Longitude" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_Stations_Governorate_NameAr",
                table: "Stations");

            migrationBuilder.DropIndex(
                name: "UX_Stations_Governorate_NameEn",
                table: "Stations");

            migrationBuilder.DropIndex(
                name: "UX_Stations_Latitude_Longitude",
                table: "Stations");

            migrationBuilder.AddColumn<string>(
                name: "SeatType",
                table: "Seats",
                type: "nvarchar(15)",
                maxLength: 15,
                nullable: false,
                defaultValue: "Normal")
                .Annotation("Relational:DefaultConstraintName", "DF__Seats__SeatType__45A365D3");
        }
    }
}
