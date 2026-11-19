using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddDefaultAdministrator : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                INSERT INTO [Users] ([Id], [Name], [Surname], [Email], [Nickname], [PasswordHash],
                    [Birthday], [Role], [Elo], [IsActive])
                SELECT 'e861d0dc-e5d5-415d-9703-1033b55eb3c5', 'FarmeOrt', 'Administrator',
                    'admin@FarmeOrt.test', 'admin',
                    '600000.jTZ50+jrYF6oH39n0o23fA==.u137ZReUnRXwdxz5k+4NHOcVuZfP9LwKDM5AjI7ah4Y=',
                    '1990-01-01', 2, 1200, 1
                WHERE NOT EXISTS (
                    SELECT 1 FROM [Users] WHERE [Role] = 2 AND [IsActive] = 1
                );
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DELETE FROM [Users]
                WHERE [Id] = 'e861d0dc-e5d5-415d-9703-1033b55eb3c5'
                    AND [Email] = 'admin@FarmeOrt.test'
                    AND [Nickname] = 'admin';
                """);
        }
    }
}
