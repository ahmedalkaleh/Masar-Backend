using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Masar.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class addCancelledToPaymentStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Bookings_PaymentStatus",
                table: "Bookings");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Bookings_PaymentStatus",
                table: "Bookings",
                sql: "[PaymentStatus] IN ('Pending', 'Paid', 'Failed', 'Expired', 'Cancelled')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Bookings_PaymentStatus",
                table: "Bookings");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Bookings_PaymentStatus",
                table: "Bookings",
                sql: "[PaymentStatus] IN ('Pending', 'Paid', 'Failed', 'Expired')");
        }
    }
}
