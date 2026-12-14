using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Masar.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddProgressPercentageToTrainLiveLocation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "ProgressPercentage",
                table: "TrainLiveLocations",
                type: "float",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddCheckConstraint(
                name: "CK_TrainLiveLocations_ProgressPercentage",
                table: "TrainLiveLocations",
                sql: "[ProgressPercentage] >= 0 AND [ProgressPercentage] <= 100");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_TrainLiveLocations_ProgressPercentage",
                table: "TrainLiveLocations");

            migrationBuilder.DropColumn(
                name: "ProgressPercentage",
                table: "TrainLiveLocations");
        }
    }
}
