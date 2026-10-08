using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddTournamentChampion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ChampionId",
                table: "Tournaments",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Tournaments_ChampionId",
                table: "Tournaments",
                column: "ChampionId");

            migrationBuilder.AddForeignKey(
                name: "FK_Tournaments_Users_ChampionId",
                table: "Tournaments",
                column: "ChampionId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Tournaments_Users_ChampionId",
                table: "Tournaments");

            migrationBuilder.DropIndex(
                name: "IX_Tournaments_ChampionId",
                table: "Tournaments");

            migrationBuilder.DropColumn(
                name: "ChampionId",
                table: "Tournaments");
        }
    }
}
