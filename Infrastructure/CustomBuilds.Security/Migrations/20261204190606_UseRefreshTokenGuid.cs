using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CustomBuilds.Security.Migrations
{
    /// <inheritdoc />
    public partial class UseRefreshTokenGuid : Migration
    {
        private const string SqliteProvider = "Microsoft.EntityFrameworkCore.Sqlite";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            if (ActiveProvider == SqliteProvider)
            {
                migrationBuilder.Sql("""
                    CREATE TABLE RefreshTokensWithId (
                        Id TEXT NOT NULL PRIMARY KEY,
                        Hash TEXT NOT NULL,
                        ExpiresAt TEXT NOT NULL,
                        Revoked INTEGER NOT NULL,
                        UserId TEXT NOT NULL REFERENCES AspNetUsers (Id) ON DELETE CASCADE,
                        Version TEXT NOT NULL
                    );
                    INSERT INTO RefreshTokensWithId (Id, Hash, ExpiresAt, Revoked, UserId, Version)
                    SELECT hex(randomblob(4)) || '-' || hex(randomblob(2)) || '-' || hex(randomblob(2)) || '-' ||
                        hex(randomblob(2)) || '-' || hex(randomblob(6)), Hash, ExpiresAt, Revoked, UserId, Version
                    FROM RefreshTokens;
                    DROP TABLE RefreshTokens;
                    ALTER TABLE RefreshTokensWithId RENAME TO RefreshTokens;
                    CREATE INDEX IX_RefreshTokens_UserId ON RefreshTokens (UserId);
                    CREATE UNIQUE INDEX IX_RefreshTokens_Hash ON RefreshTokens (Hash);
                    """);
                return;
            }

            migrationBuilder.DropPrimaryKey(
                name: "PK_RefreshTokens",
                table: "RefreshTokens");

            migrationBuilder.AddColumn<Guid>(
                name: "Id",
                table: "RefreshTokens",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.Sql("UPDATE RefreshTokens SET Id = NEWID();");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                table: "RefreshTokens",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AddPrimaryKey(
                name: "PK_RefreshTokens",
                table: "RefreshTokens",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_RefreshTokens_Hash",
                table: "RefreshTokens",
                column: "Hash",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            if (ActiveProvider == SqliteProvider)
            {
                migrationBuilder.Sql("""
                    CREATE TABLE RefreshTokensWithoutId (
                        Hash TEXT NOT NULL PRIMARY KEY,
                        ExpiresAt TEXT NOT NULL,
                        Revoked INTEGER NOT NULL,
                        UserId TEXT NOT NULL REFERENCES AspNetUsers (Id) ON DELETE CASCADE,
                        Version TEXT NOT NULL
                    );
                    INSERT INTO RefreshTokensWithoutId (Hash, ExpiresAt, Revoked, UserId, Version)
                    SELECT Hash, ExpiresAt, Revoked, UserId, Version FROM RefreshTokens;
                    DROP TABLE RefreshTokens;
                    ALTER TABLE RefreshTokensWithoutId RENAME TO RefreshTokens;
                    CREATE INDEX IX_RefreshTokens_UserId ON RefreshTokens (UserId);
                    """);
                return;
            }

            migrationBuilder.DropPrimaryKey(
                name: "PK_RefreshTokens",
                table: "RefreshTokens");

            migrationBuilder.DropIndex(
                name: "IX_RefreshTokens_Hash",
                table: "RefreshTokens");

            migrationBuilder.DropColumn(
                name: "Id",
                table: "RefreshTokens");

            migrationBuilder.AddPrimaryKey(
                name: "PK_RefreshTokens",
                table: "RefreshTokens",
                column: "Hash");
        }
    }
}
