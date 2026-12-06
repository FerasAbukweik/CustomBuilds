using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CustomBuilds.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RemoveDesignPreviewImage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Designs_Images_PreviewImageId",
                table: "Designs");

            migrationBuilder.DropIndex(
                name: "IX_Designs_PreviewImageId",
                table: "Designs");

            migrationBuilder.DropColumn(
                name: "PreviewImageId",
                table: "Designs");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "PreviewImageId",
                table: "Designs",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Designs_PreviewImageId",
                table: "Designs",
                column: "PreviewImageId");

            migrationBuilder.AddForeignKey(
                name: "FK_Designs_Images_PreviewImageId",
                table: "Designs",
                column: "PreviewImageId",
                principalTable: "Images",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
