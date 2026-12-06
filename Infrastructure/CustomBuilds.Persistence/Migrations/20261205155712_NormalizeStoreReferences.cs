using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CustomBuilds.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class NormalizeStoreReferences : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Accessories_Controllers_ControllerId",
                table: "Accessories");

            migrationBuilder.DropForeignKey(
                name: "FK_ControllerParts_Controllers_ControllerId",
                table: "ControllerParts");

            migrationBuilder.DropForeignKey(
                name: "FK_Designs_Controllers_ControllerId",
                table: "Designs");

            migrationBuilder.DropForeignKey(
                name: "FK_OrderItems_Images_ProductImageId",
                table: "OrderItems");

            migrationBuilder.DropIndex(
                name: "IX_OrderItems_ProductImageId",
                table: "OrderItems");

            migrationBuilder.DropIndex(
                name: "IX_Images_SitePath",
                table: "Images");

            migrationBuilder.DropIndex(
                name: "IX_Designs_ControllerId",
                table: "Designs");

            migrationBuilder.DropIndex(
                name: "IX_ControllerParts_ControllerId_Name",
                table: "ControllerParts");

            migrationBuilder.DropIndex(
                name: "IX_Accessories_ControllerId",
                table: "Accessories");

            migrationBuilder.AddColumn<int>(
                name: "Type",
                table: "OrderItems",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "AddressId",
                table: "Orders",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<int>(
                name: "ControllerType",
                table: "Designs",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "ControllerType",
                table: "ControllerParts",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "CategoryId",
                table: "Accessories",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<int>(
                name: "ControllerType",
                table: "Accessories",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "Addresses",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Text = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Addresses", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Categories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    NormalizedName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Categories", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ControllerPrices",
                columns: table => new
                {
                    ControllerType = table.Column<int>(type: "int", nullable: false),
                    BasePrice = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    Version = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ControllerPrices", x => x.ControllerType);
                    table.CheckConstraint("CK_ControllerPrices_ControllerType", "[ControllerType] IN (1, 2)");
                });

            migrationBuilder.Sql("""
                INSERT INTO ControllerPrices (ControllerType, BasePrice, Version)
                SELECT CASE Type WHEN 'playstation' THEN 1 WHEN 'xbox' THEN 2 END, BasePrice, Version
                FROM Controllers;

                UPDATE accessory SET ControllerType = CASE controller.Type WHEN 'playstation' THEN 1 WHEN 'xbox' THEN 2 END
                FROM Accessories accessory JOIN Controllers controller ON controller.Id = accessory.ControllerId;

                UPDATE part SET ControllerType = CASE controller.Type WHEN 'playstation' THEN 1 WHEN 'xbox' THEN 2 END
                FROM ControllerParts part JOIN Controllers controller ON controller.Id = part.ControllerId;

                UPDATE design SET ControllerType = CASE controller.Type WHEN 'playstation' THEN 1 WHEN 'xbox' THEN 2 END
                FROM Designs design JOIN Controllers controller ON controller.Id = design.ControllerId;

                INSERT INTO Categories (Id, Name, NormalizedName)
                SELECT NEWID(), MIN(LTRIM(RTRIM(Category))), UPPER(LTRIM(RTRIM(Category)))
                FROM Accessories GROUP BY UPPER(LTRIM(RTRIM(Category)));

                UPDATE accessory SET CategoryId = category.Id
                FROM Accessories accessory JOIN Categories category
                    ON category.NormalizedName = UPPER(LTRIM(RTRIM(accessory.Category)));

                DECLARE @addresses TABLE (OrderId nvarchar(450) PRIMARY KEY, AddressId uniqueidentifier NOT NULL);
                INSERT INTO @addresses SELECT Id, NEWID() FROM Orders;
                INSERT INTO Addresses (Id, [Text])
                SELECT link.AddressId, orders.Address FROM Orders orders JOIN @addresses link ON link.OrderId = orders.Id;

                UPDATE orders SET AddressId = link.AddressId
                FROM Orders orders JOIN @addresses link ON link.OrderId = orders.Id;

                DECLARE @builds TABLE (OrderItemKey nvarchar(32) PRIMARY KEY, DesignId nvarchar(64) NOT NULL);
                INSERT INTO @builds
                SELECT [Key], REPLACE(CONVERT(nvarchar(36), NEWID()), '-', '')
                FROM OrderItems WHERE AccessoryId IS NULL AND DesignId IS NULL;

                INSERT INTO Designs
                    (Id, ControllerId, ControllerType, Name, Description, Position, Published, Version, PreviewImageId, IsCartBuild)
                SELECT link.DesignId, controller.Id, CASE controller.Type WHEN 'playstation' THEN 1 WHEN 'xbox' THEN 2 END,
                    line.Name, '', 0, 0, NEWID(), line.ProductImageId, 1
                FROM @builds link JOIN OrderItems line ON line.[Key] = link.OrderItemKey
                JOIN Controllers controller ON controller.Type = line.ControllerType;

                INSERT INTO DesignPartOptions (DesignId, PartKey, PartOptionId)
                SELECT DISTINCT design.Id, part.[Key], optionRow.Id
                FROM @builds link JOIN Designs design ON design.Id = link.DesignId
                JOIN OrderItemOptions purchased ON purchased.OrderItemKey = link.OrderItemKey
                JOIN ControllerParts part ON part.ControllerId = design.ControllerId AND part.Name = purchased.Part
                JOIN PartOptions optionRow ON optionRow.PartKey = part.[Key] AND optionRow.Id = purchased.OptionId;

                UPDATE line SET DesignId = link.DesignId
                FROM OrderItems line JOIN @builds link ON link.OrderItemKey = line.[Key];

                UPDATE OrderItems SET [Type] = CASE WHEN AccessoryId IS NOT NULL THEN 1 ELSE 2 END;
                """);

            migrationBuilder.DropColumn(
                name: "Position",
                table: "OrderItems");

            migrationBuilder.DropColumn(
                name: "SourceIndex",
                table: "PartOptions");

            migrationBuilder.DropColumn(
                name: "Address",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "ControllerBasePrice",
                table: "OrderItems");

            migrationBuilder.DropColumn(
                name: "ControllerType",
                table: "OrderItems");

            migrationBuilder.DropColumn(
                name: "Details",
                table: "OrderItems");

            migrationBuilder.DropColumn(
                name: "Name",
                table: "OrderItems");

            migrationBuilder.DropColumn(
                name: "ProductImageId",
                table: "OrderItems");

            migrationBuilder.DropColumn(
                name: "SitePath",
                table: "Images");

            migrationBuilder.DropColumn(
                name: "ControllerId",
                table: "Designs");

            migrationBuilder.DropColumn(
                name: "ControllerId",
                table: "ControllerParts");

            migrationBuilder.DropColumn(
                name: "Category",
                table: "Accessories");

            migrationBuilder.DropColumn(
                name: "ControllerId",
                table: "Accessories");

            migrationBuilder.DropTable(
                name: "Controllers");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_AddressId",
                table: "Orders",
                column: "AddressId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OrderItems_ItemType",
                table: "OrderItems",
                sql: "([Type] = 1 AND [AccessoryId] IS NOT NULL AND [DesignId] IS NULL) OR ([Type] = 2 AND [AccessoryId] IS NULL AND [DesignId] IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Designs_ControllerType",
                table: "Designs",
                sql: "[ControllerType] IN (1, 2)");

            migrationBuilder.CreateIndex(
                name: "IX_ControllerParts_ControllerType_Name",
                table: "ControllerParts",
                columns: new[] { "ControllerType", "Name" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_ControllerParts_ControllerType",
                table: "ControllerParts",
                sql: "[ControllerType] IN (1, 2)");

            migrationBuilder.CreateIndex(
                name: "IX_Accessories_CategoryId",
                table: "Accessories",
                column: "CategoryId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Accessories_ControllerType",
                table: "Accessories",
                sql: "[ControllerType] IN (1, 2)");

            migrationBuilder.CreateIndex(
                name: "IX_Categories_NormalizedName",
                table: "Categories",
                column: "NormalizedName",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Accessories_Categories_CategoryId",
                table: "Accessories",
                column: "CategoryId",
                principalTable: "Categories",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Orders_Addresses_AddressId",
                table: "Orders",
                column: "AddressId",
                principalTable: "Addresses",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            foreach (var table in new[] { "LegacyStoreOrderItems", "LegacyStoreDesigns", "LegacyStoreParts", "LegacyStorePrices" })
            {
                migrationBuilder.DropTable(name: table, schema: "dbo");
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            throw new NotSupportedException("Restore the pre-migration database backup to downgrade this schema.");
        }
    }
}
