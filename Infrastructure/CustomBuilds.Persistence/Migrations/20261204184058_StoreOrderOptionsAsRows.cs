using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CustomBuilds.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class StoreOrderOptionsAsRows : Migration
    {
        private const string SqliteProvider = "Microsoft.EntityFrameworkCore.Sqlite";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "ControllerBasePrice",
                table: "OrderItems",
                type: ActiveProvider == SqliteProvider ? "TEXT" : "decimal(12,2)",
                precision: 12,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ControllerType",
                table: "OrderItems",
                type: "nvarchar(16)",
                maxLength: 16,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "OrderItemOptions",
                columns: table => new
                {
                    Position = table.Column<int>(type: "int", nullable: false),
                    OrderItemKey = table.Column<string>(type: "nvarchar(32)", nullable: false),
                    Part = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    OptionId = table.Column<string>(type: "nvarchar(215)", maxLength: 215, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Price = table.Column<decimal>(type: ActiveProvider == SqliteProvider ? "TEXT" : "decimal(12,2)", precision: 12, scale: 2, nullable: false)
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

            // Move purchased options out of the legacy JSON column before removing it.
            if (ActiveProvider == SqliteProvider)
            {
                migrationBuilder.Sql("""
                    UPDATE OrderItems
                    SET ControllerType = json_extract(ConfigurationSnapshot, '$.ControllerType'),
                        ControllerBasePrice = json_extract(ConfigurationSnapshot, '$.BasePrice')
                    WHERE ConfigurationSnapshot IS NOT NULL;

                    INSERT INTO OrderItemOptions (OrderItemKey, Position, Part, OptionId, Name, Price)
                    SELECT item."Key", entry.key, json_extract(entry.value, '$.Part'),
                        json_extract(entry.value, '$.OptionId'), json_extract(entry.value, '$.Name'),
                        json_extract(entry.value, '$.Price')
                    FROM OrderItems AS item, json_each(item.ConfigurationSnapshot, '$.Options') AS entry;

                    ALTER TABLE OrderItems DROP COLUMN ConfigurationSnapshot;
                    """);
                return;
            }

            migrationBuilder.Sql("""
                UPDATE OrderItems
                SET ControllerType = JSON_VALUE(ConfigurationSnapshot, '$.ControllerType'),
                    ControllerBasePrice = CONVERT(decimal(12,2), JSON_VALUE(ConfigurationSnapshot, '$.BasePrice'))
                WHERE ConfigurationSnapshot IS NOT NULL;

                INSERT INTO OrderItemOptions (OrderItemKey, Position, Part, OptionId, Name, Price)
                SELECT item.[Key], entry.[key], JSON_VALUE(entry.value, '$.Part'),
                    JSON_VALUE(entry.value, '$.OptionId'), JSON_VALUE(entry.value, '$.Name'),
                    CONVERT(decimal(12,2), JSON_VALUE(entry.value, '$.Price'))
                FROM OrderItems AS item
                CROSS APPLY OPENJSON(item.ConfigurationSnapshot, '$.Options') AS entry;
                """);

            migrationBuilder.DropColumn(
                name: "ConfigurationSnapshot",
                table: "OrderItems");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "selected_designs",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "Thumbnail",
                table: "PartOptions",
                type: "nvarchar(512)",
                maxLength: 512,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "PartOptions",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "TrackingNumber",
                table: "Orders",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Carrier",
                table: "Orders",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Address",
                table: "Orders",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Designs",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                table: "Designs",
                type: "nvarchar(600)",
                maxLength: 600,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Controllers",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "ControllerParts",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "DefaultOptionId",
                table: "ControllerParts",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "XboxImage",
                table: "Accessories",
                type: "nvarchar(2048)",
                maxLength: 2048,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Accessories",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "Image",
                table: "Accessories",
                type: "nvarchar(2048)",
                maxLength: 2048,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                table: "Accessories",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Category",
                table: "Accessories",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ConfigurationSnapshot",
                table: "OrderItems",
                type: ActiveProvider == SqliteProvider ? "TEXT" : "nvarchar(max)",
                nullable: true);

            if (ActiveProvider == SqliteProvider)
            {
                migrationBuilder.Sql("""
                    UPDATE OrderItems
                    SET ConfigurationSnapshot = json_object(
                        'ControllerType', ControllerType,
                        'BasePrice', CAST(ControllerBasePrice AS NUMERIC),
                        'Options', json((
                            SELECT json_group_array(json_object(
                                'Part', Part, 'OptionId', OptionId, 'Name', Name, 'Price', CAST(Price AS NUMERIC)))
                            FROM (
                                SELECT Part, OptionId, Name, Price
                                FROM OrderItemOptions
                                WHERE OrderItemKey = OrderItems."Key"
                                ORDER BY Position
                            )
                        )))
                    WHERE ControllerType IS NOT NULL;

                    DROP TABLE OrderItemOptions;
                    ALTER TABLE OrderItems DROP COLUMN ControllerBasePrice;
                    ALTER TABLE OrderItems DROP COLUMN ControllerType;
                    """);
                return;
            }

            migrationBuilder.Sql("""
                UPDATE item
                SET ConfigurationSnapshot = (
                    SELECT item.ControllerType AS ControllerType, item.ControllerBasePrice AS BasePrice,
                        JSON_QUERY((
                            SELECT Part, OptionId, Name, Price
                            FROM OrderItemOptions
                            WHERE OrderItemKey = item.[Key]
                            ORDER BY Position
                            FOR JSON PATH
                        )) AS Options
                    FOR JSON PATH, WITHOUT_ARRAY_WRAPPER
                )
                FROM OrderItems AS item
                WHERE item.ControllerType IS NOT NULL;
                """);

            migrationBuilder.DropTable(name: "OrderItemOptions");
            migrationBuilder.DropColumn(name: "ControllerBasePrice", table: "OrderItems");
            migrationBuilder.DropColumn(name: "ControllerType", table: "OrderItems");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "selected_designs",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: "Thumbnail",
                table: "PartOptions",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(512)",
                oldMaxLength: 512);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "PartOptions",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: "TrackingNumber",
                table: "Orders",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Carrier",
                table: "Orders",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(64)",
                oldMaxLength: 64,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Address",
                table: "Orders",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(300)",
                oldMaxLength: 300);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Designs",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                table: "Designs",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(600)",
                oldMaxLength: 600);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Controllers",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "ControllerParts",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(150)",
                oldMaxLength: 150);

            migrationBuilder.AlterColumn<string>(
                name: "DefaultOptionId",
                table: "ControllerParts",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(64)",
                oldMaxLength: 64,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "XboxImage",
                table: "Accessories",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(2048)",
                oldMaxLength: 2048,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Accessories",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: "Image",
                table: "Accessories",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(2048)",
                oldMaxLength: 2048);

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                table: "Accessories",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(500)",
                oldMaxLength: 500,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Category",
                table: "Accessories",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50);
        }
    }
}
