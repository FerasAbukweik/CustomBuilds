using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CustomBuilds.Security.Migrations
{
    /// <inheritdoc />
    public partial class IdentityGuidKeys : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM AspNetUsers WHERE LEN(Id) <> 36 OR TRY_CONVERT(uniqueidentifier, Id) IS NULL)
                    OR EXISTS (SELECT 1 FROM AspNetRoles WHERE LEN(Id) <> 36 OR TRY_CONVERT(uniqueidentifier, Id) IS NULL)
                    THROW 51002, 'Identity contains a user or role ID that cannot be preserved as a GUID.', 1;
                """);
            DropKeyConstraints(migrationBuilder);
            migrationBuilder.AlterColumn<Guid>(
                name: "UserId",
                table: "RefreshTokens",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.AlterColumn<Guid>(
                name: "UserId",
                table: "AspNetUserTokens",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                table: "AspNetUsers",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.AlterColumn<Guid>(
                name: "RoleId",
                table: "AspNetUserRoles",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.AlterColumn<Guid>(
                name: "UserId",
                table: "AspNetUserRoles",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.AlterColumn<Guid>(
                name: "UserId",
                table: "AspNetUserLogins",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.AlterColumn<Guid>(
                name: "UserId",
                table: "AspNetUserClaims",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                table: "AspNetRoles",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.AlterColumn<Guid>(
                name: "RoleId",
                table: "AspNetRoleClaims",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");
            RestoreKeyConstraints(migrationBuilder);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            DropKeyConstraints(migrationBuilder);
            migrationBuilder.AlterColumn<string>(
                name: "UserId",
                table: "RefreshTokens",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AlterColumn<string>(
                name: "UserId",
                table: "AspNetUserTokens",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AlterColumn<string>(
                name: "Id",
                table: "AspNetUsers",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AlterColumn<string>(
                name: "RoleId",
                table: "AspNetUserRoles",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AlterColumn<string>(
                name: "UserId",
                table: "AspNetUserRoles",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AlterColumn<string>(
                name: "UserId",
                table: "AspNetUserLogins",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AlterColumn<string>(
                name: "UserId",
                table: "AspNetUserClaims",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AlterColumn<string>(
                name: "Id",
                table: "AspNetRoles",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AlterColumn<string>(
                name: "RoleId",
                table: "AspNetRoleClaims",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            foreach (var (table, column, _) in ForeignKeys)
                migrationBuilder.Sql($"UPDATE [{table}] SET [{column}] = LOWER([{column}])");
            migrationBuilder.Sql("""
                SET QUOTED_IDENTIFIER ON;
                UPDATE [AspNetUsers] SET [Id] = LOWER([Id]);
                UPDATE [AspNetRoles] SET [Id] = LOWER([Id]);
                """);
            RestoreKeyConstraints(migrationBuilder);
        }

        private static readonly (string Table, string Column, string Principal)[] ForeignKeys =
        [
            ("AspNetRoleClaims", "RoleId", "AspNetRoles"),
            ("AspNetUserClaims", "UserId", "AspNetUsers"),
            ("AspNetUserLogins", "UserId", "AspNetUsers"),
            ("AspNetUserRoles", "RoleId", "AspNetRoles"),
            ("AspNetUserRoles", "UserId", "AspNetUsers"),
            ("AspNetUserTokens", "UserId", "AspNetUsers"),
            ("RefreshTokens", "UserId", "AspNetUsers")
        ];

        private static readonly (string Table, string Column)[] Indexes =
        [
            ("AspNetRoleClaims", "RoleId"), ("AspNetUserClaims", "UserId"),
            ("AspNetUserLogins", "UserId"), ("AspNetUserRoles", "RoleId"), ("RefreshTokens", "UserId")
        ];

        private static readonly (string Table, string[] Columns)[] PrimaryKeys =
        [
            ("AspNetUsers", ["Id"]), ("AspNetRoles", ["Id"]), ("AspNetUserRoles", ["UserId", "RoleId"]),
            ("AspNetUserTokens", ["UserId", "LoginProvider", "Name"])
        ];

        private static void DropKeyConstraints(MigrationBuilder migrationBuilder)
        {
            foreach (var (table, column, principal) in ForeignKeys)
                migrationBuilder.DropForeignKey($"FK_{table}_{principal}_{column}", table);
            foreach (var (table, column) in Indexes)
                migrationBuilder.DropIndex($"IX_{table}_{column}", table);
            foreach (var (table, _) in PrimaryKeys)
                migrationBuilder.DropPrimaryKey($"PK_{table}", table);
        }

        private static void RestoreKeyConstraints(MigrationBuilder migrationBuilder)
        {
            foreach (var (table, columns) in PrimaryKeys)
                migrationBuilder.AddPrimaryKey($"PK_{table}", table, columns);
            foreach (var (table, column) in Indexes)
                migrationBuilder.CreateIndex($"IX_{table}_{column}", table, column);
            foreach (var (table, column, principal) in ForeignKeys)
                migrationBuilder.AddForeignKey($"FK_{table}_{principal}_{column}", table, column, principal,
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
        }
    }
}
