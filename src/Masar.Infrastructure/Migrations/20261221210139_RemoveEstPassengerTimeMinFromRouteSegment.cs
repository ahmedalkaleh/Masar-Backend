using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Masar.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RemoveEstPassengerTimeMinFromRouteSegment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EstPassengerTimeMin",
                table: "RouteSegments");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "EstPassengerTimeMin",
                table: "RouteSegments",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }
    }
}
