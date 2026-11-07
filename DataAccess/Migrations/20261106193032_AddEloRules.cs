using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddEloRules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "EloRuleId",
                table: "Tournaments",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("6f1f2a54-3b0e-4d57-9a38-0c7f4b6f2d11"));

            migrationBuilder.CreateTable(
                name: "EloRules",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    KFactor = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EloRules", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "EloRules",
                columns: new[] { "Id", "KFactor", "Name" },
                values: new object[] { new Guid("6f1f2a54-3b0e-4d57-9a38-0c7f4b6f2d11"), 32, "Estándar" });

            migrationBuilder.CreateIndex(
                name: "IX_Tournaments_EloRuleId",
                table: "Tournaments",
                column: "EloRuleId");

            migrationBuilder.CreateIndex(
                name: "IX_EloRules_Name",
                table: "EloRules",
                column: "Name",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Tournaments_EloRules_EloRuleId",
                table: "Tournaments",
                column: "EloRuleId",
                principalTable: "EloRules",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Tournaments_EloRules_EloRuleId",
                table: "Tournaments");

            migrationBuilder.DropTable(
                name: "EloRules");

            migrationBuilder.DropIndex(
                name: "IX_Tournaments_EloRuleId",
                table: "Tournaments");

            migrationBuilder.DropColumn(
                name: "EloRuleId",
                table: "Tournaments");
        }
    }
}
