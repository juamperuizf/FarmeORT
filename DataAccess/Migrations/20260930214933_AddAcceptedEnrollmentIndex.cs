using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddAcceptedEnrollmentIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Enrollments_TournamentId",
                table: "Enrollments");

            migrationBuilder.CreateIndex(
                name: "IX_Enrollments_TournamentId_PlayerId",
                table: "Enrollments",
                columns: new[] { "TournamentId", "PlayerId" },
                unique: true,
                filter: "[Status] = 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Enrollments_TournamentId_PlayerId",
                table: "Enrollments");

            migrationBuilder.CreateIndex(
                name: "IX_Enrollments_TournamentId",
                table: "Enrollments",
                column: "TournamentId");
        }
    }
}
