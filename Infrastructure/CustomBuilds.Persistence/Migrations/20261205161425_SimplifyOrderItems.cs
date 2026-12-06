using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CustomBuilds.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SimplifyOrderItems : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OrderItemOptions");

            migrationBuilder.RenameColumn(
                name: "Price",
                table: "OrderItems",
                newName: "ItemPrice");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "ItemPrice",
                table: "OrderItems",
                newName: "Price");

            migrationBuilder.CreateTable(
                name: "OrderItemOptions",
                columns: table => new
                {
                    OrderItemKey = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Position = table.Column<int>(type: "int", nullable: false),
                    LegacyReference = table.Column<string>(type: "nvarchar(215)", maxLength: 215, nullable: true),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    OptionId = table.Column<string>(type: "nvarchar(215)", maxLength: 215, nullable: false),
                    Part = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Price = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderItemOptions", x => new { x.OrderItemKey, x.Position });
                    table.ForeignKey(
                        name: "FK_OrderItemOptions_OrderItems_OrderItemKey",
                        column: x => x.OrderItemKey,
                        principalTable: "OrderItems",
                        principalColumn: "Key",
                        onDelete: ReferentialAction.Cascade);
                });
        }
    }
}
