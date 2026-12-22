using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Masar.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class UpdateExpireAtDefaultTo15Minutes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<DateTime>(
                name: "ExpiresAt",
                table: "Bookings",
                type: "datetime2",
                nullable: false,
                defaultValueSql: "DATEADD(minute,15,GETUTCDATE())",
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldDefaultValueSql: "DATEADD(minute,10,GETUTCDATE())")
                .Annotation("Relational:DefaultConstraintName", "DF__Bookings__ExpiresAt__45F365D3")
                .OldAnnotation("Relational:DefaultConstraintName", "DF__Bookings__ExpiresAt__45F365D3");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<DateTime>(
                name: "ExpiresAt",
                table: "Bookings",
                type: "datetime2",
                nullable: false,
                defaultValueSql: "DATEADD(minute,10,GETUTCDATE())",
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldDefaultValueSql: "DATEADD(minute,15,GETUTCDATE())")
                .Annotation("Relational:DefaultConstraintName", "DF__Bookings__ExpiresAt__45F365D3")
                .OldAnnotation("Relational:DefaultConstraintName", "DF__Bookings__ExpiresAt__45F365D3");
        }
    }
}
