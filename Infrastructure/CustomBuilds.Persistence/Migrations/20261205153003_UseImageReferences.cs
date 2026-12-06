using System;
using System.Text.Json;
using CustomBuilds.Persistence.Import;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CustomBuilds.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class UseImageReferences : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ControllerParts_Code",
                table: "ControllerParts");

            migrationBuilder.DropIndex(
                name: "IX_ControllerParts_ControllerId",
                table: "ControllerParts");

            migrationBuilder.AddColumn<Guid>(
                name: "FrontImageId",
                table: "PartOptions",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "RearImageId",
                table: "PartOptions",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SitePath",
                table: "Images",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            CopyImageReferences(migrationBuilder);

            migrationBuilder.DropColumn(
                name: "Code",
                table: "PartOptions");

            migrationBuilder.DropColumn(
                name: "Thumbnail",
                table: "PartOptions");

            migrationBuilder.DropColumn(
                name: "Image",
                table: "OrderItems");

            migrationBuilder.DropColumn(
                name: "Code",
                table: "Designs");

            migrationBuilder.DropColumn(
                name: "ThumbnailWebp",
                table: "Designs");

            migrationBuilder.DropColumn(
                name: "Code",
                table: "ControllerParts");

            migrationBuilder.DropColumn(
                name: "Code",
                table: "Accessories");

            migrationBuilder.DropColumn(
                name: "Image",
                table: "Accessories");

            migrationBuilder.DropColumn(
                name: "XboxImage",
                table: "Accessories");

            migrationBuilder.CreateIndex(
                name: "IX_PartOptions_FrontImageId",
                table: "PartOptions",
                column: "FrontImageId");

            migrationBuilder.CreateIndex(
                name: "IX_PartOptions_RearImageId",
                table: "PartOptions",
                column: "RearImageId");

            migrationBuilder.CreateIndex(
                name: "IX_Images_SitePath",
                table: "Images",
                column: "SitePath",
                unique: true,
                filter: "[SitePath] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ControllerParts_ControllerId_Name",
                table: "ControllerParts",
                columns: new[] { "ControllerId", "Name" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_PartOptions_Images_FrontImageId",
                table: "PartOptions",
                column: "FrontImageId",
                principalTable: "Images",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PartOptions_Images_RearImageId",
                table: "PartOptions",
                column: "RearImageId",
                principalTable: "Images",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        private static void CopyImageReferences(MigrationBuilder migrationBuilder)
        {
            var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);
            var images = JsonSerializer.Serialize(CatalogImageImport.ReadManifest<CatalogImageEntry[]>("catalog-images.json"), jsonOptions)
                .Replace("'", "''");
            var layers = JsonSerializer.Serialize(CatalogImageImport.ReadManifest<ControllerImageLink[]>("controller-image-links.json"), jsonOptions)
                .Replace("'", "''");

            migrationBuilder.Sql($"""
                DECLARE @assets TABLE ([Path] nvarchar(300) PRIMARY KEY, PublicId nvarchar(255), Url nvarchar(2048));
                INSERT INTO @assets SELECT [Path], PublicId, Url FROM OPENJSON(N'{images}')
                    WITH ([Path] nvarchar(300) '$.path', PublicId nvarchar(255) '$.publicId', Url nvarchar(2048) '$.url');

                INSERT INTO Images (Id, PublicId, Url)
                SELECT NEWID(), asset.PublicId, asset.Url FROM @assets asset
                WHERE NOT EXISTS (SELECT 1 FROM Images image WHERE image.PublicId = asset.PublicId);

                UPDATE image SET SitePath = asset.[Path] FROM Images image
                JOIN @assets asset ON asset.PublicId = image.PublicId
                WHERE asset.PublicId LIKE 'custombuilds/site/%' OR asset.PublicId LIKE 'custombuilds/accessories/%';

                UPDATE design SET PreviewImageId = image.Id FROM Designs design
                JOIN @assets asset ON asset.[Path] = 'assets/designs/' + design.Code + '.webp'
                JOIN Images image ON image.PublicId = asset.PublicId WHERE design.PreviewImageId IS NULL;

                UPDATE optionRow SET ThumbnailImageId = image.Id FROM PartOptions optionRow
                JOIN @assets asset ON asset.[Path] = optionRow.Thumbnail OR asset.Url = optionRow.Thumbnail
                JOIN Images image ON image.PublicId = asset.PublicId WHERE optionRow.ThumbnailImageId IS NULL;

                UPDATE accessory SET ProductImageId = image.Id FROM Accessories accessory
                JOIN @assets asset ON asset.[Path] = accessory.Image OR asset.Url = accessory.Image
                JOIN Images image ON image.PublicId = asset.PublicId WHERE accessory.ProductImageId IS NULL;

                UPDATE accessory SET XboxProductImageId = image.Id FROM Accessories accessory
                JOIN @assets asset ON asset.[Path] = accessory.XboxImage OR asset.Url = accessory.XboxImage
                JOIN Images image ON image.PublicId = asset.PublicId WHERE accessory.XboxProductImageId IS NULL;

                UPDATE line SET ProductImageId = image.Id FROM OrderItems line
                JOIN @assets asset ON asset.[Path] = line.Image OR asset.Url = line.Image
                JOIN Images image ON image.PublicId = asset.PublicId WHERE line.ProductImageId IS NULL;

                UPDATE optionRow SET FrontImageId = frontImage.Id, RearImageId = rearImage.Id
                FROM PartOptions optionRow
                JOIN ControllerParts part ON part.[Key] = optionRow.PartKey
                JOIN Controllers controller ON controller.Id = part.ControllerId
                JOIN OPENJSON(N'{layers}') WITH (
                    Platform nvarchar(16) '$.platform', Part nvarchar(150) '$.part',
                    SourceIndex int '$.sourceIndex', Front nvarchar(300) '$.front', Rear nvarchar(300) '$.rear'
                ) layer ON layer.Platform = controller.Type AND layer.Part = part.Name AND layer.SourceIndex = optionRow.SourceIndex
                LEFT JOIN @assets frontAsset ON frontAsset.[Path] = layer.Front
                LEFT JOIN @assets rearAsset ON rearAsset.[Path] = layer.Rear
                LEFT JOIN Images frontImage ON frontImage.PublicId = frontAsset.PublicId
                LEFT JOIN Images rearImage ON rearImage.PublicId = rearAsset.PublicId;

                IF EXISTS (SELECT 1 FROM Designs WHERE ThumbnailWebp IS NOT NULL AND PreviewImageId IS NULL)
                    OR EXISTS (SELECT 1 FROM PartOptions WHERE Thumbnail <> '' AND ThumbnailImageId IS NULL)
                    OR EXISTS (SELECT 1 FROM Accessories WHERE (Image <> '' AND ProductImageId IS NULL)
                        OR (XboxImage <> '' AND XboxProductImageId IS NULL))
                    OR EXISTS (SELECT 1 FROM OrderItems WHERE Image <> '' AND ProductImageId IS NULL)
                    THROW 50002, 'Upload unlinked legacy images before removing their columns.', 1;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PartOptions_Images_FrontImageId",
                table: "PartOptions");

            migrationBuilder.DropForeignKey(
                name: "FK_PartOptions_Images_RearImageId",
                table: "PartOptions");

            migrationBuilder.DropIndex(
                name: "IX_PartOptions_FrontImageId",
                table: "PartOptions");

            migrationBuilder.DropIndex(
                name: "IX_PartOptions_RearImageId",
                table: "PartOptions");

            migrationBuilder.DropIndex(
                name: "IX_Images_SitePath",
                table: "Images");

            migrationBuilder.DropIndex(
                name: "IX_ControllerParts_ControllerId_Name",
                table: "ControllerParts");

            migrationBuilder.DropColumn(
                name: "FrontImageId",
                table: "PartOptions");

            migrationBuilder.DropColumn(
                name: "RearImageId",
                table: "PartOptions");

            migrationBuilder.DropColumn(
                name: "SitePath",
                table: "Images");

            migrationBuilder.AddColumn<string>(
                name: "Code",
                table: "PartOptions",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Thumbnail",
                table: "PartOptions",
                type: "nvarchar(512)",
                maxLength: 512,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Image",
                table: "OrderItems",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Code",
                table: "Designs",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "ThumbnailWebp",
                table: "Designs",
                type: "varbinary(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Code",
                table: "ControllerParts",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Code",
                table: "Accessories",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Image",
                table: "Accessories",
                type: "nvarchar(2048)",
                maxLength: 2048,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "XboxImage",
                table: "Accessories",
                type: "nvarchar(2048)",
                maxLength: 2048,
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE part SET Code = controller.Type + ':' + part.Name
                FROM ControllerParts part JOIN Controllers controller ON controller.Id = part.ControllerId;

                UPDATE optionRow SET Thumbnail = image.Url FROM PartOptions optionRow
                JOIN Images image ON image.Id = optionRow.ThumbnailImageId;

                UPDATE accessory SET Image = image.Url FROM Accessories accessory
                JOIN Images image ON image.Id = accessory.ProductImageId;

                UPDATE accessory SET XboxImage = image.Url FROM Accessories accessory
                JOIN Images image ON image.Id = accessory.XboxProductImageId;

                UPDATE line SET Image = image.Url FROM OrderItems line
                JOIN Images image ON image.Id = line.ProductImageId;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_ControllerParts_Code",
                table: "ControllerParts",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ControllerParts_ControllerId",
                table: "ControllerParts",
                column: "ControllerId");
        }
    }
}
