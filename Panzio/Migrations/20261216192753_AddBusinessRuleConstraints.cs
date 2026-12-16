using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Panzio.Migrations
{
    /// <inheritdoc />
    public partial class AddBusinessRuleConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddCheckConstraint(
                name: "CK_Reviews_Rating",
                table: "Reviews",
                sql: "Rating BETWEEN 1 AND 5");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Bookings_Dates",
                table: "Bookings",
                sql: "CheckOut > CheckIn");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Bookings_GuestCount",
                table: "Bookings",
                sql: "NumberOfGuests > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Bookings_TotalPrice",
                table: "Bookings",
                sql: "TotalPrice >= 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Reviews_Rating",
                table: "Reviews");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Bookings_Dates",
                table: "Bookings");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Bookings_GuestCount",
                table: "Bookings");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Bookings_TotalPrice",
                table: "Bookings");
        }
    }
}
