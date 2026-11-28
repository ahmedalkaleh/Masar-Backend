using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Masar.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RemovePassengerAndLinkBookingToUser : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK__Bookings__PassengerID__6D0D32F4",
                table: "Bookings");

            migrationBuilder.DropTable(
                name: "Passengers");

            migrationBuilder.RenameColumn(
                name: "PassengerID",
                table: "Bookings",
                newName: "UserID");

            migrationBuilder.RenameIndex(
                name: "IX_Bookings_PassengerID",
                table: "Bookings",
                newName: "IX_Bookings_UserID");

            migrationBuilder.AddForeignKey(
                name: "FK__Bookings__UserID__6D0D3287",
                table: "Bookings",
                column: "UserID",
                principalTable: "User",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK__Bookings__UserID__6D0D3287",
                table: "Bookings");

            migrationBuilder.RenameColumn(
                name: "UserID",
                table: "Bookings",
                newName: "PassengerID");

            migrationBuilder.RenameIndex(
                name: "IX_Bookings_UserID",
                table: "Bookings",
                newName: "IX_Bookings_PassengerID");

            migrationBuilder.CreateTable(
                name: "Passengers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PersonID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, defaultValueSql: "(getutcdate())")
                        .Annotation("Relational:DefaultConstraintName", "DF__Passengers__CreatedAt__45F365D3"),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    LastModifiedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LastModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Customer", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Passengers_Persons_PersonID",
                        column: x => x.PersonID,
                        principalTable: "Persons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Passengers_PersonID",
                table: "Passengers",
                column: "PersonID");

            migrationBuilder.AddForeignKey(
                name: "FK__Bookings__PassengerID__6D0D32F4",
                table: "Bookings",
                column: "PassengerID",
                principalTable: "Passengers",
                principalColumn: "Id");
        }
    }
}
