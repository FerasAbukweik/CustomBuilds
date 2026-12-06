using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CustomBuilds.Security.Migrations
{
    /// <inheritdoc />
    public partial class DeleteUsedRefreshTokens : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DELETE FROM [RefreshTokens] WHERE [Revoked] = 1;");

            migrationBuilder.DropColumn(
                name: "Revoked",
                table: "RefreshTokens");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "Revoked",
                table: "RefreshTokens",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }
    }
}
