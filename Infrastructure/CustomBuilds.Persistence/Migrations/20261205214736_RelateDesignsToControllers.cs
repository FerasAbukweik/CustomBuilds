using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CustomBuilds.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RelateDesignsToControllers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Designs_ControllerType",
                table: "Designs",
                column: "ControllerType");

            migrationBuilder.AddForeignKey(
                name: "FK_Designs_Controllers_ControllerType",
                table: "Designs",
                column: "ControllerType",
                principalTable: "Controllers",
                principalColumn: "Type",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Designs_Controllers_ControllerType",
                table: "Designs");

            migrationBuilder.DropIndex(
                name: "IX_Designs_ControllerType",
                table: "Designs");
        }
    }
}
