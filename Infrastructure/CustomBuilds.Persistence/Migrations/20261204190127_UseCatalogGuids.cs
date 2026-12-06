using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CustomBuilds.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class UseCatalogGuids : Migration
    {
        private const string SqliteProvider = "Microsoft.EntityFrameworkCore.Sqlite";

        private static readonly (string Table, string Column, ReferentialAction Delete)[] ControllerLinks =
        [
            ("CartItems", "ControllerId", ReferentialAction.Restrict),
            ("ControllerParts", "ControllerId", ReferentialAction.Restrict),
            ("Designs", "ControllerId", ReferentialAction.Restrict)
        ];

        private static readonly (string Table, string Constraint)[] CatalogLinks =
        [
            ("CartItemPartOptions", "FK_CartItemPartOptions_PartOptions_PartKey_PartOptionId"),
            ("CartItems", "FK_CartItems_Accessories_AccessoryId"),
            ("DesignPartOptions", "FK_DesignPartOptions_Designs_DesignId"),
            ("DesignPartOptions", "FK_DesignPartOptions_PartOptions_PartKey_PartOptionId"),
            ("OrderItems", "FK_OrderItems_Accessories_AccessoryId"),
            ("OrderItems", "FK_OrderItems_Designs_DesignId"),
            ("PartOptions", "FK_PartOptions_ControllerParts_PartKey"),
            ("selected_designs", "FK_selected_designs_Designs_DesignId")
        ];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Code",
                table: "PartOptions",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Code",
                table: "Designs",
                type: "nvarchar(64)",
                maxLength: 64,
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
                name: "LegacyReference",
                table: "OrderItemOptions",
                type: "nvarchar(215)",
                maxLength: 215,
                nullable: true);

            var sqlite = ActiveProvider == SqliteProvider;
            if (!sqlite)
            {
                DropControllerLinks(migrationBuilder);
                ResizeControllerKeys(migrationBuilder, 32, 16);
            }

            Remap(migrationBuilder, sqlite, forward: true);

            if (!sqlite)
            {
                AddControllerLinks(migrationBuilder);
            }

            migrationBuilder.CreateIndex(
                name: "IX_Controllers_Type",
                table: "Controllers",
                column: "Type",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ControllerParts_Code",
                table: "ControllerParts",
                column: "Code",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Controllers_Type",
                table: "Controllers");

            migrationBuilder.DropIndex(
                name: "IX_ControllerParts_Code",
                table: "ControllerParts");

            var sqlite = ActiveProvider == SqliteProvider;
            if (!sqlite)
            {
                DropControllerLinks(migrationBuilder);
            }

            Remap(migrationBuilder, sqlite, forward: false);

            if (!sqlite)
            {
                ResizeControllerKeys(migrationBuilder, 16, 32);
                AddControllerLinks(migrationBuilder);
            }

            if (sqlite)
            {
                migrationBuilder.Sql("""
                    ALTER TABLE OrderItemOptions DROP COLUMN LegacyReference;
                    ALTER TABLE PartOptions DROP COLUMN Code;
                    ALTER TABLE Designs DROP COLUMN Code;
                    ALTER TABLE ControllerParts DROP COLUMN Code;
                    ALTER TABLE Accessories DROP COLUMN Code;
                    """);
                return;
            }

            migrationBuilder.DropColumn(name: "LegacyReference", table: "OrderItemOptions");
            migrationBuilder.DropColumn(
                name: "Code",
                table: "PartOptions");

            migrationBuilder.DropColumn(
                name: "Code",
                table: "Designs");

            migrationBuilder.DropColumn(
                name: "Code",
                table: "ControllerParts");

            migrationBuilder.DropColumn(
                name: "Code",
                table: "Accessories");

        }

        private static void DropControllerLinks(MigrationBuilder migration)
        {
            foreach (var (table, column, _) in ControllerLinks)
            {
                migration.DropForeignKey($"FK_{table}_Controllers_{column}", table);
            }
        }

        private static void AddControllerLinks(MigrationBuilder migration)
        {
            foreach (var (table, column, onDelete) in ControllerLinks)
            {
                migration.AddForeignKey(
                    name: $"FK_{table}_Controllers_{column}",
                    table: table,
                    column: column,
                    principalTable: "Controllers",
                    principalColumn: "Id",
                    onDelete: onDelete);
            }
        }

        private static void ResizeControllerKeys(
            MigrationBuilder migration,
            int length,
            int oldLength)
        {
            migration.DropPrimaryKey(name: "PK_Controllers", table: "Controllers");
            migration.AlterColumn<string>(name: "Id", table: "Controllers", type: $"nvarchar({length})",
                maxLength: length, nullable: false, oldClrType: typeof(string),
                oldType: $"nvarchar({oldLength})", oldMaxLength: oldLength);
            migration.AddPrimaryKey(name: "PK_Controllers", table: "Controllers", column: "Id");

            foreach (var (table, column, _) in ControllerLinks)
            {
                var nullable = table == "CartItems";
                migration.AlterColumn<string>(name: column, table: table, type: $"nvarchar({length})",
                    maxLength: length, nullable: nullable, oldClrType: typeof(string),
                    oldType: $"nvarchar({oldLength})", oldMaxLength: oldLength, oldNullable: nullable);
            }
        }

        private static void Remap(
            MigrationBuilder migration,
            bool sqlite,
            bool forward)
        {
            var prefix = sqlite ? "" : "#";
            var concat = sqlite ? "||" : "+";
            var guid = sqlite ? "lower(hex(randomblob(16)))" : "LOWER(REPLACE(CONVERT(varchar(36), NEWID()), '-', ''))";
            var controller = prefix + "cb_controller";
            var part = prefix + "cb_part";
            var option = prefix + "cb_option";
            var accessory = prefix + "cb_accessory";
            var design = prefix + "cb_design";

            string CreateMap(string temporary, string fields, string source)
            {
                return sqlite
                    ? $"CREATE TEMP TABLE {temporary} AS SELECT {fields} FROM {source};"
                    : $"SELECT {fields} INTO {temporary} FROM {source};";
            }

            if (sqlite)
            {
                migration.Sql("PRAGMA defer_foreign_keys = ON;");
            }
            else
            {
                foreach (var (table, constraint) in CatalogLinks)
                {
                    migration.Sql($"ALTER TABLE [{table}] NOCHECK CONSTRAINT [{constraint}];");
                }
            }

            migration.Sql(CreateMap(controller, $"Id AS SourceId, {(forward ? guid : "Type")} AS DestinationId", "Controllers"));
            migration.Sql(CreateMap(part, $"[Key] AS SourceId, {(forward ? guid : "Code")} AS DestinationId", "ControllerParts"));
            migration.Sql(CreateMap(option, $"PartKey, Id AS SourceId, {(forward ? guid : "COALESCE(Code, Id)")} AS DestinationId", "PartOptions"));
            migration.Sql(CreateMap(accessory, $"Id AS SourceId, {(forward ? guid : "COALESCE(Code, Id)")} AS DestinationId", "Accessories"));
            migration.Sql(CreateMap(design, $"Id AS SourceId, {(forward ? guid : $"COALESCE(Code, 'custom-' {concat} Id)")} AS DestinationId", "Designs"));

            // Rows from older orders may refer to retired options. Preserve the historical code
            // and assign an ID without creating a live catalog record for a deleted option.
            if (forward)
            {
                migration.Sql($"""
                    UPDATE OrderItemOptions
                    SET LegacyReference = OptionId,
                        OptionId = COALESCE((SELECT DestinationId FROM {option}
                            WHERE PartKey {concat} '/' {concat} SourceId = OrderItemOptions.OptionId), {guid});
                    """);
            }
            else
            {
                migration.Sql($"""
                    UPDATE OrderItemOptions
                    SET OptionId = COALESCE(LegacyReference, (
                        SELECT p.DestinationId {concat} '/' {concat} o.DestinationId
                        FROM {option} o JOIN {part} p ON p.SourceId = o.PartKey
                        WHERE o.SourceId = OrderItemOptions.OptionId), OptionId);
                    """);
            }

            migration.Sql($"""
                UPDATE ControllerParts
                SET DefaultOptionId = (SELECT DestinationId FROM {option}
                    WHERE PartKey = ControllerParts.[Key] AND SourceId = ControllerParts.DefaultOptionId)
                WHERE DefaultOptionId IS NOT NULL;
                """);

            foreach (var table in new[] { "CartItemPartOptions", "DesignPartOptions" })
            {
                migration.Sql($"""
                    UPDATE {table}
                    SET PartOptionId = (SELECT DestinationId FROM {option}
                            WHERE PartKey = {table}.PartKey AND SourceId = {table}.PartOptionId),
                        PartKey = (SELECT DestinationId FROM {part} WHERE SourceId = {table}.PartKey);
                    """);
            }

            migration.Sql($"""
                UPDATE PartOptions
                SET {(forward ? "Code = Id," : "")}
                    Id = (SELECT DestinationId FROM {option}
                        WHERE PartKey = PartOptions.PartKey AND SourceId = PartOptions.Id),
                    PartKey = (SELECT DestinationId FROM {part} WHERE SourceId = PartOptions.PartKey);
                """);

            foreach (var table in new[] { "ControllerParts", "Designs", "CartItems" })
            {
                UpdateReference(migration, table, "ControllerId", controller);
            }

            foreach (var table in new[] { "DesignPartOptions", "OrderItems", "selected_designs" })
            {
                UpdateReference(migration, table, "DesignId", design);
            }

            foreach (var table in new[] { "CartItems", "OrderItems" })
            {
                UpdateReference(migration, table, "AccessoryId", accessory);
            }

            foreach (var (table, key, map) in new[]
                     {
                         ("Accessories", "Id", accessory),
                         ("Designs", "Id", design),
                         ("ControllerParts", "[Key]", part),
                         ("Controllers", "Id", controller)
                     })
            {
                if (forward && table != "Controllers")
                {
                    migration.Sql($"UPDATE {table} SET Code = {key};");
                }

                UpdateReference(migration, table, key, map);
            }

            foreach (var temporary in new[] { controller, part, option, accessory, design })
            {
                migration.Sql($"DROP TABLE {temporary};");
            }

            if (!sqlite)
            {
                foreach (var (table, constraint) in CatalogLinks)
                {
                    migration.Sql($"ALTER TABLE [{table}] WITH CHECK CHECK CONSTRAINT [{constraint}];");
                }
            }
        }

        private static void UpdateReference(
            MigrationBuilder migration,
            string table,
            string column,
            string map)
        {
            migration.Sql($"""
                UPDATE {table}
                SET {column} = (SELECT DestinationId FROM {map} WHERE SourceId = {table}.{column})
                WHERE {column} IS NOT NULL;
                """);
        }
    }
}
