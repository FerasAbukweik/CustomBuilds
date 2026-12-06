using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CustomBuilds.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class StoreImages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ThumbnailImageId",
                table: "PartOptions",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ProductImageId",
                table: "OrderItems",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "PreviewImageId",
                table: "Designs",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ProductImageId",
                table: "Accessories",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "XboxProductImageId",
                table: "Accessories",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Images",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PublicId = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    Url = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Images", x => x.Id);
                });

            // Preserve existing Cloudinary previews before removing the old columns.
            migrationBuilder.Sql("""
                INSERT INTO Images (Id, PublicId, Url)
                SELECT NEWID(), PreviewPublicId, MIN(PreviewUrl)
                FROM Designs
                WHERE NULLIF(PreviewPublicId, '') IS NOT NULL AND NULLIF(PreviewUrl, '') IS NOT NULL
                GROUP BY PreviewPublicId;

                UPDATE design
                SET PreviewImageId = image.Id
                FROM Designs design
                INNER JOIN Images image ON image.PublicId = design.PreviewPublicId
                WHERE NULLIF(design.PreviewUrl, '') IS NOT NULL;
                """);

            migrationBuilder.DropColumn(
                name: "PreviewPublicId",
                table: "Designs");

            migrationBuilder.DropColumn(
                name: "PreviewUrl",
                table: "Designs");

            migrationBuilder.CreateIndex(
                name: "IX_PartOptions_ThumbnailImageId",
                table: "PartOptions",
                column: "ThumbnailImageId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderItems_ProductImageId",
                table: "OrderItems",
                column: "ProductImageId");

            migrationBuilder.CreateIndex(
                name: "IX_Designs_PreviewImageId",
                table: "Designs",
                column: "PreviewImageId");

            migrationBuilder.CreateIndex(
                name: "IX_Accessories_ProductImageId",
                table: "Accessories",
                column: "ProductImageId");

            migrationBuilder.CreateIndex(
                name: "IX_Accessories_XboxProductImageId",
                table: "Accessories",
                column: "XboxProductImageId");

            migrationBuilder.CreateIndex(
                name: "IX_Images_PublicId",
                table: "Images",
                column: "PublicId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Accessories_Images_ProductImageId",
                table: "Accessories",
                column: "ProductImageId",
                principalTable: "Images",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Accessories_Images_XboxProductImageId",
                table: "Accessories",
                column: "XboxProductImageId",
                principalTable: "Images",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Designs_Images_PreviewImageId",
                table: "Designs",
                column: "PreviewImageId",
                principalTable: "Images",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_OrderItems_Images_ProductImageId",
                table: "OrderItems",
                column: "ProductImageId",
                principalTable: "Images",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PartOptions_Images_ThumbnailImageId",
                table: "PartOptions",
                column: "ThumbnailImageId",
                principalTable: "Images",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Accessories_Images_ProductImageId",
                table: "Accessories");

            migrationBuilder.DropForeignKey(
                name: "FK_Accessories_Images_XboxProductImageId",
                table: "Accessories");

            migrationBuilder.DropForeignKey(
                name: "FK_Designs_Images_PreviewImageId",
                table: "Designs");

            migrationBuilder.DropForeignKey(
                name: "FK_OrderItems_Images_ProductImageId",
                table: "OrderItems");

            migrationBuilder.DropForeignKey(
                name: "FK_PartOptions_Images_ThumbnailImageId",
                table: "PartOptions");

            migrationBuilder.AddColumn<string>(
                name: "PreviewPublicId",
                table: "Designs",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PreviewUrl",
                table: "Designs",
                type: "nvarchar(2048)",
                maxLength: 2048,
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE design
                SET PreviewPublicId = image.PublicId, PreviewUrl = image.Url
                FROM Designs design
                INNER JOIN Images image ON image.Id = design.PreviewImageId;
                """);

            migrationBuilder.DropTable(
                name: "Images");

            migrationBuilder.DropIndex(
                name: "IX_PartOptions_ThumbnailImageId",
                table: "PartOptions");

            migrationBuilder.DropIndex(
                name: "IX_OrderItems_ProductImageId",
                table: "OrderItems");

            migrationBuilder.DropIndex(
                name: "IX_Designs_PreviewImageId",
                table: "Designs");

            migrationBuilder.DropIndex(
                name: "IX_Accessories_ProductImageId",
                table: "Accessories");

            migrationBuilder.DropIndex(
                name: "IX_Accessories_XboxProductImageId",
                table: "Accessories");

            migrationBuilder.DropColumn(
                name: "ThumbnailImageId",
                table: "PartOptions");

            migrationBuilder.DropColumn(
                name: "ProductImageId",
                table: "OrderItems");

            migrationBuilder.DropColumn(
                name: "PreviewImageId",
                table: "Designs");

            migrationBuilder.DropColumn(
                name: "ProductImageId",
                table: "Accessories");

            migrationBuilder.DropColumn(
                name: "XboxProductImageId",
                table: "Accessories");


        }
    }
}
