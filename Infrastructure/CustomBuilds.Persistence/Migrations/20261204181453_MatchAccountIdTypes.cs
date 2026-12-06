using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CustomBuilds.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class MatchAccountIdTypes : Migration
    {
        private const string SqliteProvider = "Microsoft.EntityFrameworkCore.Sqlite";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            if (ActiveProvider == SqliteProvider)
            {
                // SQLite already stores these columns as text. Match the GUID format used for Identity keys.
                migrationBuilder.Sql("UPDATE Orders SET AccountId = UPPER(AccountId);");
                migrationBuilder.Sql("UPDATE Carts SET AccountId = UPPER(AccountId) WHERE AccountId IS NOT NULL;");
                return;
            }

            migrationBuilder.AlterColumn<Guid>(
                name: "AccountId",
                table: "Orders",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.AlterColumn<Guid>(
                name: "AccountId",
                table: "Carts",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(36)",
                oldMaxLength: 36,
                oldNullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            if (ActiveProvider == SqliteProvider)
            {
                migrationBuilder.Sql("UPDATE Orders SET AccountId = LOWER(AccountId);");
                migrationBuilder.Sql("UPDATE Carts SET AccountId = LOWER(AccountId) WHERE AccountId IS NOT NULL;");
                return;
            }

            migrationBuilder.AlterColumn<string>(
                name: "AccountId",
                table: "Orders",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AlterColumn<string>(
                name: "AccountId",
                table: "Carts",
                type: "nvarchar(36)",
                maxLength: 36,
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);
        }
    }
}
