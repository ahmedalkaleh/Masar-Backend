using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Masar.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RemoveCancelledFromTrainStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Trains_Status",
                table: "Trains");

            migrationBuilder.AlterColumn<byte>(
                name: "Status",
                table: "Trains",
                type: "tinyint",
                nullable: false,
                defaultValue: (byte)0,
                comment: "0 -> Active, 1 -> Inactive, 2 -> Maintenance.",
                oldClrType: typeof(byte),
                oldType: "tinyint",
                oldDefaultValue: (byte)0,
                oldComment: "0 -> Active, 1 -> Inactive, 2 -> Maintenance, 3 -> Cancelled.")
                .Annotation("Relational:DefaultConstraintName", "DF__Trains__Status__44FF419A")
                .OldAnnotation("Relational:DefaultConstraintName", "DF__Trains__Status__44FF419A");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Trains_Status",
                table: "Trains",
                sql: "[Status] IN (0, 1, 2)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Trains_Status",
                table: "Trains");

            migrationBuilder.AlterColumn<byte>(
                name: "Status",
                table: "Trains",
                type: "tinyint",
                nullable: false,
                defaultValue: (byte)0,
                comment: "0 -> Active, 1 -> Inactive, 2 -> Maintenance, 3 -> Cancelled.",
                oldClrType: typeof(byte),
                oldType: "tinyint",
                oldDefaultValue: (byte)0,
                oldComment: "0 -> Active, 1 -> Inactive, 2 -> Maintenance.")
                .Annotation("Relational:DefaultConstraintName", "DF__Trains__Status__44FF419A")
                .OldAnnotation("Relational:DefaultConstraintName", "DF__Trains__Status__44FF419A");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Trains_Status",
                table: "Trains",
                sql: "[Status] IN (0, 1, 2, 3)");
        }
    }
}
