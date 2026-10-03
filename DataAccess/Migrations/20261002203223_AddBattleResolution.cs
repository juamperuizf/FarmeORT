using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddBattleResolution : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Comment",
                table: "Battles",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "EloChangePlayerA",
                table: "Battles",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "EloChangePlayerB",
                table: "Battles",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Comment",
                table: "Battles");

            migrationBuilder.DropColumn(
                name: "EloChangePlayerA",
                table: "Battles");

            migrationBuilder.DropColumn(
                name: "EloChangePlayerB",
                table: "Battles");
        }
    }
}
