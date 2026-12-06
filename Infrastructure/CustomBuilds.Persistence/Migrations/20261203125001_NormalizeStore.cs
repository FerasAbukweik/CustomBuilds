using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CustomBuilds.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class NormalizeStore : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Keep the original payloads until the startup import commits.
            migrationBuilder.Sql("""
                SELECT [Key], Version, OptionsJson INTO dbo.LegacyStoreParts FROM dbo.PartInventories;
                SELECT Platform, BasePrice, Version INTO dbo.LegacyStorePrices FROM dbo.ControllerPrices;
                SELECT Id, Platform, Name, Description, FinishesJson, Position, Published, Version
                INTO dbo.LegacyStoreDesigns FROM dbo.Designs;
                SELECT Id, ItemsJson INTO dbo.LegacyStoreOrderItems FROM dbo.Orders;
                DELETE FROM dbo.Designs;
                """);

            migrationBuilder.DropTable(
                name: "ControllerPrices");

            migrationBuilder.DropTable(
                name: "PartInventories");

            migrationBuilder.DropColumn(
                name: "ItemsJson",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "FinishesJson",
                table: "Designs");

            migrationBuilder.DropColumn(
                name: "Platform",
                table: "Designs");

            migrationBuilder.RenameColumn(
                name: "Stage",
                table: "Orders",
                newName: "Status");

            migrationBuilder.AddColumn<string>(
                name: "Currency",
                table: "Orders",
                type: "nvarchar(3)",
                maxLength: 3,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ControllerId",
                table: "Designs",
                type: "nvarchar(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PartOptionIdsJson",
                table: "Designs",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "[]");

            migrationBuilder.AddColumn<byte[]>(
                name: "ThumbnailWebp",
                table: "Designs",
                type: "varbinary(max)",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Controllers",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    Type = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    BasePrice = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    Version = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Controllers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "OrderItems",
                columns: table => new
                {
                    Key = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    OrderId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Position = table.Column<int>(type: "int", nullable: false),
                    AccessoryId = table.Column<string>(type: "nvarchar(64)", nullable: true),
                    DesignId = table.Column<string>(type: "nvarchar(64)", nullable: true),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Details = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Price = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    Qty = table.Column<int>(type: "int", nullable: false),
                    Image = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ConfigurationSnapshot = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderItems", x => x.Key);
                    table.ForeignKey(
                        name: "FK_OrderItems_Accessories_AccessoryId",
                        column: x => x.AccessoryId,
                        principalTable: "Accessories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrderItems_Designs_DesignId",
                        column: x => x.DesignId,
                        principalTable: "Designs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrderItems_Orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "Orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "selected_designs",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    DesignId = table.Column<string>(type: "nvarchar(64)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_selected_designs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_selected_designs_Designs_DesignId",
                        column: x => x.DesignId,
                        principalTable: "Designs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ControllerParts",
                columns: table => new
                {
                    Key = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    ControllerId = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ControllerSide = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: false),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    DefaultOptionId = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Version = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ControllerParts", x => x.Key);
                    table.ForeignKey(
                        name: "FK_ControllerParts_Controllers_ControllerId",
                        column: x => x.ControllerId,
                        principalTable: "Controllers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PartOptions",
                columns: table => new
                {
                    PartKey = table.Column<string>(type: "nvarchar(150)", nullable: false),
                    Id = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Position = table.Column<int>(type: "int", nullable: false),
                    SourceIndex = table.Column<int>(type: "int", nullable: true),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Price = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    Stock = table.Column<int>(type: "int", nullable: false),
                    Visible = table.Column<bool>(type: "bit", nullable: false),
                    Color = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Thumbnail = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PartOptions", x => new { x.PartKey, x.Id });
                    table.ForeignKey(
                        name: "FK_PartOptions_ControllerParts_PartKey",
                        column: x => x.PartKey,
                        principalTable: "ControllerParts",
                        principalColumn: "Key",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Designs_ControllerId",
                table: "Designs",
                column: "ControllerId");

            migrationBuilder.CreateIndex(
                name: "IX_ControllerParts_ControllerId",
                table: "ControllerParts",
                column: "ControllerId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderItems_AccessoryId",
                table: "OrderItems",
                column: "AccessoryId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderItems_DesignId",
                table: "OrderItems",
                column: "DesignId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderItems_OrderId",
                table: "OrderItems",
                column: "OrderId");

            migrationBuilder.CreateIndex(
                name: "IX_selected_designs_DesignId",
                table: "selected_designs",
                column: "DesignId",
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
            throw new NotSupportedException("Restore the pre-migration database backup to roll back the store schema.");
        }
    }
}
