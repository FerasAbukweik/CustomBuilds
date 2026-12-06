using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace CustomBuilds.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TrackRequestCacheVersions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CacheGroupVersions",
                columns: table => new
                {
                    Name = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Version = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CacheGroupVersions", x => x.Name);
                });

            migrationBuilder.InsertData(
                table: "CacheGroupVersions",
                columns: new[] { "Name", "Version" },
                values: new object[,]
                {
                    { "accessories", new Guid("00000000-0000-0000-0000-000000000000") },
                    { "controller-parts", new Guid("00000000-0000-0000-0000-000000000000") },
                    { "controller-prices", new Guid("00000000-0000-0000-0000-000000000000") },
                    { "designs", new Guid("00000000-0000-0000-0000-000000000000") },
                    { "order-reports", new Guid("00000000-0000-0000-0000-000000000000") }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CacheGroupVersions");
        }
    }
}
