using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CustomBuilds.Persistence.Migrations
{
    public partial class RenameControllerPricesToControllers : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint("CK_ControllerPrices_ControllerType", "ControllerPrices");
            migrationBuilder.DropPrimaryKey("PK_ControllerPrices", "ControllerPrices");

            migrationBuilder.RenameTable(name: "ControllerPrices", newName: "Controllers");
            migrationBuilder.RenameColumn(name: "ControllerType", table: "Controllers", newName: "Type");
            migrationBuilder.AddColumn<string>(
                name: "Name",
                table: "Controllers",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.UpdateData("Controllers", "Type", 1, "Name", "PlayStation");
            migrationBuilder.UpdateData("Controllers", "Type", 2, "Name", "Xbox");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Controllers",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AddPrimaryKey("PK_Controllers", "Controllers", "Type");
            migrationBuilder.AddCheckConstraint("CK_Controllers_Type", "Controllers", "[Type] IN (1, 2)");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint("CK_Controllers_Type", "Controllers");
            migrationBuilder.DropPrimaryKey("PK_Controllers", "Controllers");
            migrationBuilder.DropColumn(name: "Name", table: "Controllers");

            migrationBuilder.RenameColumn(name: "Type", table: "Controllers", newName: "ControllerType");
            migrationBuilder.RenameTable(name: "Controllers", newName: "ControllerPrices");

            migrationBuilder.AddPrimaryKey("PK_ControllerPrices", "ControllerPrices", "ControllerType");
            migrationBuilder.AddCheckConstraint(
                "CK_ControllerPrices_ControllerType",
                "ControllerPrices",
                "[ControllerType] IN (1, 2)");
        }
    }
}
