using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CustomBuilds.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RelateAccessoriesAndCartDesigns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Accessories_Images_XboxProductImageId",
                table: "Accessories");

            migrationBuilder.DropForeignKey(
                name: "FK_CartItems_Controllers_ControllerId",
                table: "CartItems");

            migrationBuilder.AddColumn<bool>(
                name: "IsCartBuild",
                table: "Designs",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "DesignId",
                table: "CartItems",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ControllerId",
                table: "Accessories",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "");

            migrationBuilder.Sql("""
                DECLARE @ps5 nvarchar(32) = (SELECT Id FROM Controllers WHERE Type = 'playstation');
                DECLARE @xbox nvarchar(32) = (SELECT Id FROM Controllers WHERE Type = 'xbox');

                IF EXISTS (SELECT 1 FROM Accessories) AND (@ps5 IS NULL OR @xbox IS NULL)
                    THROW 50003, 'Configure PS5 and Xbox before splitting existing accessories.', 1;

                DECLARE @accessories TABLE (OriginalId nvarchar(64) PRIMARY KEY, XboxId nvarchar(64) NOT NULL);
                INSERT INTO @accessories
                SELECT Id, REPLACE(CONVERT(nvarchar(36), NEWID()), '-', '') FROM Accessories;

                INSERT INTO Accessories (Id, ControllerId, Name, Category, Price, Description, Contents, Enabled, Version, ProductImageId)
                SELECT map.XboxId, @xbox, item.Name, item.Category, item.Price, item.Description, item.Contents,
                    item.Enabled, NEWID(), COALESCE(item.XboxProductImageId, item.ProductImageId)
                FROM Accessories item JOIN @accessories map ON map.OriginalId = item.Id;

                UPDATE item SET ControllerId = @ps5 FROM Accessories item
                JOIN @accessories map ON map.OriginalId = item.Id;

                UPDATE line SET AccessoryId = map.XboxId FROM CartItems line
                JOIN @accessories map ON map.OriginalId = line.AccessoryId
                WHERE line.AccessoryPlatform = 'xbox';

                UPDATE line SET AccessoryId = map.XboxId FROM OrderItems line
                JOIN @accessories map ON map.OriginalId = line.AccessoryId
                JOIN Accessories item ON item.Id = map.OriginalId
                WHERE line.ProductImageId = item.XboxProductImageId
                    AND (item.ProductImageId IS NULL OR item.ProductImageId <> item.XboxProductImageId);

                DECLARE @cartDesigns TABLE (CartItemId nvarchar(32) PRIMARY KEY, DesignId nvarchar(64) NOT NULL);
                INSERT INTO @cartDesigns
                SELECT Id, REPLACE(CONVERT(nvarchar(36), NEWID()), '-', '')
                FROM CartItems WHERE ControllerId IS NOT NULL;

                INSERT INTO Designs (Id, ControllerId, Name, Description, Position, Published, Version, IsCartBuild)
                SELECT link.DesignId, controller.Id, controller.Name, '', 0, 0, NEWID(), 1
                FROM @cartDesigns link JOIN CartItems line ON line.Id = link.CartItemId
                JOIN Controllers controller ON controller.Id = line.ControllerId;

                INSERT INTO DesignPartOptions (DesignId, PartKey, PartOptionId)
                SELECT link.DesignId, selected.PartKey, selected.PartOptionId
                FROM @cartDesigns link JOIN CartItemPartOptions selected ON selected.CartItemId = link.CartItemId;

                UPDATE line SET DesignId = link.DesignId
                FROM CartItems line JOIN @cartDesigns link ON link.CartItemId = line.Id;
                """);

            migrationBuilder.DropTable(
                name: "CartItemPartOptions");

            migrationBuilder.DropIndex(
                name: "IX_CartItems_ControllerId",
                table: "CartItems");

            migrationBuilder.DropIndex(
                name: "IX_Accessories_XboxProductImageId",
                table: "Accessories");

            migrationBuilder.DropColumn(
                name: "AccessoryPlatform",
                table: "CartItems");

            migrationBuilder.DropColumn(
                name: "ControllerId",
                table: "CartItems");

            migrationBuilder.DropColumn(
                name: "Position",
                table: "CartItems");

            migrationBuilder.DropColumn(
                name: "XboxProductImageId",
                table: "Accessories");

            migrationBuilder.CreateIndex(
                name: "IX_CartItems_DesignId",
                table: "CartItems",
                column: "DesignId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CartItems_ItemReference",
                table: "CartItems",
                sql: "([AccessoryId] IS NOT NULL AND [DesignId] IS NULL) OR ([AccessoryId] IS NULL AND [DesignId] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_Accessories_ControllerId",
                table: "Accessories",
                column: "ControllerId");

            migrationBuilder.AddForeignKey(
                name: "FK_Accessories_Controllers_ControllerId",
                table: "Accessories",
                column: "ControllerId",
                principalTable: "Controllers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CartItems_Designs_DesignId",
                table: "CartItems",
                column: "DesignId",
                principalTable: "Designs",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Accessories_Controllers_ControllerId",
                table: "Accessories");

            migrationBuilder.DropForeignKey(
                name: "FK_CartItems_Designs_DesignId",
                table: "CartItems");

            migrationBuilder.DropIndex(
                name: "IX_CartItems_DesignId",
                table: "CartItems");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CartItems_ItemReference",
                table: "CartItems");

            migrationBuilder.DropIndex(
                name: "IX_Accessories_ControllerId",
                table: "Accessories");

            migrationBuilder.AddColumn<string>(
                name: "AccessoryPlatform",
                table: "CartItems",
                type: "nvarchar(16)",
                maxLength: 16,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ControllerId",
                table: "CartItems",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Position",
                table: "CartItems",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "XboxProductImageId",
                table: "Accessories",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CartItemPartOptions",
                columns: table => new
                {
                    CartItemId = table.Column<string>(type: "nvarchar(32)", nullable: false),
                    PartKey = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    PartOptionId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CartItemPartOptions", x => new { x.CartItemId, x.PartKey, x.PartOptionId });
                    table.ForeignKey(
                        name: "FK_CartItemPartOptions_CartItems_CartItemId",
                        column: x => x.CartItemId,
                        principalTable: "CartItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CartItemPartOptions_PartOptions_PartKey_PartOptionId",
                        columns: x => new { x.PartKey, x.PartOptionId },
                        principalTable: "PartOptions",
                        principalColumns: new[] { "PartKey", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.Sql("""
                UPDATE line SET ControllerId = design.ControllerId
                FROM CartItems line JOIN Designs design ON design.Id = line.DesignId;

                UPDATE line SET AccessoryPlatform = controller.Type
                FROM CartItems line JOIN Accessories accessory ON accessory.Id = line.AccessoryId
                JOIN Controllers controller ON controller.Id = accessory.ControllerId;

                INSERT INTO CartItemPartOptions (CartItemId, PartKey, PartOptionId)
                SELECT line.Id, selected.PartKey, selected.PartOptionId
                FROM CartItems line JOIN DesignPartOptions selected ON selected.DesignId = line.DesignId;

                WITH positions AS (
                    SELECT Id, ROW_NUMBER() OVER(PARTITION BY CartId ORDER BY Id) - 1 AS Ordering FROM CartItems
                )
                UPDATE line SET Position = positions.Ordering FROM CartItems line
                JOIN positions ON positions.Id = line.Id;
                """);

            migrationBuilder.DropColumn(
                name: "IsCartBuild",
                table: "Designs");

            migrationBuilder.DropColumn(
                name: "DesignId",
                table: "CartItems");

            migrationBuilder.DropColumn(
                name: "ControllerId",
                table: "Accessories");

            migrationBuilder.CreateIndex(
                name: "IX_CartItems_ControllerId",
                table: "CartItems",
                column: "ControllerId");

            migrationBuilder.CreateIndex(
                name: "IX_Accessories_XboxProductImageId",
                table: "Accessories",
                column: "XboxProductImageId");

            migrationBuilder.CreateIndex(
                name: "IX_CartItemPartOptions_PartKey_PartOptionId",
                table: "CartItemPartOptions",
                columns: new[] { "PartKey", "PartOptionId" });

            migrationBuilder.AddForeignKey(
                name: "FK_Accessories_Images_XboxProductImageId",
                table: "Accessories",
                column: "XboxProductImageId",
                principalTable: "Images",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CartItems_Controllers_ControllerId",
                table: "CartItems",
                column: "ControllerId",
                principalTable: "Controllers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
