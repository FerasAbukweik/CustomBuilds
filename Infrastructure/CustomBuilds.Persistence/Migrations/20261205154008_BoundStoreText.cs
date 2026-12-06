using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CustomBuilds.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class BoundStoreText : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Color",
                table: "PartOptions",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "OrderItems",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "Details",
                table: "OrderItems",
                type: "nvarchar(4000)",
                maxLength: 4000,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "Contents",
                table: "Accessories",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.Sql("""
                ALTER TABLE dbo.LegacyStoreDesigns ALTER COLUMN Platform nvarchar(16) NOT NULL;
                ALTER TABLE dbo.LegacyStoreDesigns ALTER COLUMN Name nvarchar(100) NOT NULL;
                ALTER TABLE dbo.LegacyStoreDesigns ALTER COLUMN Description nvarchar(600) NOT NULL;
                """);

            CompressArchive(migrationBuilder, "LegacyStoreParts", "OptionsJson");
            CompressArchive(migrationBuilder, "LegacyStoreDesigns", "FinishesJson");
            CompressArchive(migrationBuilder, "LegacyStoreOrderItems", "ItemsJson");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Color",
                table: "PartOptions",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(64)",
                oldMaxLength: 64);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "OrderItems",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: "Details",
                table: "OrderItems",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(4000)",
                oldMaxLength: 4000);

            migrationBuilder.AlterColumn<string>(
                name: "Contents",
                table: "Accessories",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(1000)",
                oldMaxLength: 1000,
                oldNullable: true);

            RestoreArchive(migrationBuilder, "LegacyStoreParts", "OptionsJson");
            RestoreArchive(migrationBuilder, "LegacyStoreDesigns", "FinishesJson");
            RestoreArchive(migrationBuilder, "LegacyStoreOrderItems", "ItemsJson");

            migrationBuilder.Sql("""
                ALTER TABLE dbo.LegacyStoreDesigns ALTER COLUMN Platform nvarchar(max) NOT NULL;
                ALTER TABLE dbo.LegacyStoreDesigns ALTER COLUMN Name nvarchar(max) NOT NULL;
                ALTER TABLE dbo.LegacyStoreDesigns ALTER COLUMN Description nvarchar(max) NOT NULL;
                """);
        }

        private static void CompressArchive(MigrationBuilder migrationBuilder, string table, string column)
        {
            var data = column + "Compressed";
            migrationBuilder.AddColumn<byte[]>(data, table, type: "varbinary(max)", nullable: true);
            migrationBuilder.Sql($"UPDATE dbo.[{table}] SET [{data}] = COMPRESS([{column}]);");
            migrationBuilder.AlterColumn<byte[]>(data, table, type: "varbinary(max)", nullable: false,
                oldClrType: typeof(byte[]), oldType: "varbinary(max)", oldNullable: true);
            migrationBuilder.DropColumn(column, table);
        }

        private static void RestoreArchive(MigrationBuilder migrationBuilder, string table, string column)
        {
            var data = column + "Compressed";
            migrationBuilder.AddColumn<string>(column, table, type: "nvarchar(max)", nullable: true);
            migrationBuilder.Sql($"UPDATE dbo.[{table}] SET [{column}] = CONVERT(nvarchar(max), DECOMPRESS([{data}]));");
            migrationBuilder.AlterColumn<string>(column, table, type: "nvarchar(max)", nullable: false,
                oldClrType: typeof(string), oldType: "nvarchar(max)", oldNullable: true);
            migrationBuilder.DropColumn(data, table);
        }
    }
}
