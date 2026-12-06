using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CustomBuilds.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class UseControllerIdOnDesigns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Designs_Controllers_ControllerType",
                table: "Designs");

            migrationBuilder.DropIndex(
                name: "IX_Designs_ControllerType",
                table: "Designs");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Designs_ControllerType",
                table: "Designs");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Controllers",
                table: "Controllers");

            migrationBuilder.AddColumn<Guid>(
                name: "Id",
                table: "Controllers",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ControllerId",
                table: "Designs",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.Sql("""
                EXEC(N'UPDATE [Controllers] SET [Id] = NEWID();');
                EXEC(N'UPDATE d SET [ControllerId] = c.[Id]
                FROM [Designs] AS d
                INNER JOIN [Controllers] AS c ON c.[Type] = d.[ControllerType];');
                """);

            migrationBuilder.AlterColumn<Guid>(
                name: "Id", table: "Controllers", type: "uniqueidentifier", nullable: false,
                oldClrType: typeof(Guid), oldType: "uniqueidentifier", oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "ControllerId", table: "Designs", type: "uniqueidentifier", nullable: false,
                oldClrType: typeof(Guid), oldType: "uniqueidentifier", oldNullable: true);

            migrationBuilder.DropColumn(name: "ControllerType", table: "Designs");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Controllers",
                table: "Controllers",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_Designs_ControllerId",
                table: "Designs",
                column: "ControllerId");

            migrationBuilder.CreateIndex(
                name: "IX_Controllers_Type",
                table: "Controllers",
                column: "Type",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Designs_Controllers_ControllerId",
                table: "Designs",
                column: "ControllerId",
                principalTable: "Controllers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Designs_Controllers_ControllerId",
                table: "Designs");

            migrationBuilder.DropIndex(
                name: "IX_Designs_ControllerId",
                table: "Designs");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Controllers",
                table: "Controllers");

            migrationBuilder.DropIndex(
                name: "IX_Controllers_Type",
                table: "Controllers");

            migrationBuilder.AddColumn<int>(
                name: "ControllerType",
                table: "Designs",
                type: "int",
                nullable: true);

            migrationBuilder.Sql("""
                EXEC(N'UPDATE d SET [ControllerType] = c.[Type]
                FROM [Designs] AS d
                INNER JOIN [Controllers] AS c ON c.[Id] = d.[ControllerId];');
                """);

            migrationBuilder.AlterColumn<int>(
                name: "ControllerType", table: "Designs", type: "int", nullable: false,
                oldClrType: typeof(int), oldType: "int", oldNullable: true);

            migrationBuilder.DropColumn(name: "ControllerId", table: "Designs");
            migrationBuilder.DropColumn(name: "Id", table: "Controllers");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Controllers",
                table: "Controllers",
                column: "Type");

            migrationBuilder.CreateIndex(
                name: "IX_Designs_ControllerType",
                table: "Designs",
                column: "ControllerType");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Designs_ControllerType",
                table: "Designs",
                sql: "[ControllerType] IN (1, 2)");

            migrationBuilder.AddForeignKey(
                name: "FK_Designs_Controllers_ControllerType",
                table: "Designs",
                column: "ControllerType",
                principalTable: "Controllers",
                principalColumn: "Type",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
