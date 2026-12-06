using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CustomBuilds.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RelateDesignPartOptions : Migration
    {
        private const string SqliteProvider = "Microsoft.EntityFrameworkCore.Sqlite";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DesignPartOptions",
                columns: table => new
                {
                    DesignId = table.Column<string>(type: "nvarchar(64)", nullable: false),
                    PartKey = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    PartOptionId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DesignPartOptions", x => new { x.DesignId, x.PartKey, x.PartOptionId });
                    table.ForeignKey(
                        name: "FK_DesignPartOptions_Designs_DesignId",
                        column: x => x.DesignId,
                        principalTable: "Designs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_DesignPartOptions_PartOptions_PartKey_PartOptionId",
                        columns: x => new { x.PartKey, x.PartOptionId },
                        principalTable: "PartOptions",
                        principalColumns: new[] { "PartKey", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            // An unresolved legacy reference fails the NOT NULL constraint before the old column is removed.
            migrationBuilder.Sql(ActiveProvider == SqliteProvider
                ? """
                    INSERT INTO DesignPartOptions (DesignId, PartKey, PartOptionId)
                    SELECT DISTINCT d.Id, p.PartKey, p.Id
                    FROM Designs AS d
                    CROSS JOIN json_each(d.PartOptionIdsJson) AS ref
                    LEFT JOIN (
                        SELECT po.PartKey, po.Id, cp.ControllerId
                        FROM PartOptions AS po JOIN ControllerParts AS cp ON cp.[Key] = po.PartKey
                    ) AS p ON p.ControllerId = d.ControllerId AND ref.value = p.PartKey || '/' || p.Id;
                    """
                : """
                    INSERT INTO DesignPartOptions (DesignId, PartKey, PartOptionId)
                    SELECT DISTINCT d.Id, p.PartKey, p.Id
                    FROM Designs AS d
                    CROSS APPLY OPENJSON(d.PartOptionIdsJson) AS ref
                    LEFT JOIN (
                        SELECT po.PartKey, po.Id, cp.ControllerId
                        FROM PartOptions AS po JOIN ControllerParts AS cp ON cp.[Key] = po.PartKey
                    ) AS p ON p.ControllerId = d.ControllerId AND ref.[value] = p.PartKey + '/' + p.Id;
                    """);

            migrationBuilder.CreateIndex(
                name: "IX_DesignPartOptions_PartKey_PartOptionId",
                table: "DesignPartOptions",
                columns: new[] { "PartKey", "PartOptionId" });

            if (ActiveProvider == SqliteProvider)
            {
                // Avoid a table rebuild using the SQL Server column types in the migration snapshot.
                migrationBuilder.Sql("ALTER TABLE Designs DROP COLUMN PartOptionIdsJson;");
            }
            else
            {
                migrationBuilder.DropColumn(name: "PartOptionIdsJson", table: "Designs");
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PartOptionIdsJson",
                table: "Designs",
                type: ActiveProvider == SqliteProvider ? "TEXT" : "nvarchar(max)",
                nullable: false,
                defaultValue: "[]");

            migrationBuilder.Sql(ActiveProvider == SqliteProvider
                ? """
                    UPDATE Designs
                    SET PartOptionIdsJson = (
                        SELECT json_group_array(link.PartKey || '/' || link.PartOptionId)
                        FROM DesignPartOptions AS link WHERE link.DesignId = Designs.Id
                    );
                    """
                : """
                    UPDATE d
                    SET PartOptionIdsJson = COALESCE((
                        SELECT '[' + STRING_AGG('"' + STRING_ESCAPE(link.PartKey + '/' + link.PartOptionId, 'json') + '"', ',') + ']'
                        FROM DesignPartOptions AS link WHERE link.DesignId = d.Id
                    ), '[]')
                    FROM Designs AS d;
                    """);

            migrationBuilder.DropTable(
                name: "DesignPartOptions");
        }
    }
}
