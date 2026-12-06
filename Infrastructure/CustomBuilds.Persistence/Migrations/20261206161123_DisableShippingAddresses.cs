using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CustomBuilds.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class DisableShippingAddresses : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "Disabled",
                table: "Addresses",
                type: "bit",
                nullable: false,
                defaultValue: false);

            // Keep historical order links and enable only the six most recently used unique addresses.
            migrationBuilder.Sql("""
                EXEC(N'
                WITH LastUse AS (
                    SELECT a.Id, o.AccountId, a.[Text], MAX(o.PlacedAt) AS UsedAt
                    FROM dbo.Addresses a
                    JOIN dbo.Orders o ON o.AddressId = a.Id
                    WHERE a.[Text] <> N''''
                    GROUP BY a.Id, o.AccountId, a.[Text]
                ), UniqueAddresses AS (
                    SELECT Id, AccountId, UsedAt,
                        ROW_NUMBER() OVER (PARTITION BY AccountId, [Text] ORDER BY UsedAt DESC, Id) AS CopyNumber
                    FROM LastUse
                ), Ranked AS (
                    SELECT Id, ROW_NUMBER() OVER (PARTITION BY AccountId ORDER BY UsedAt DESC, Id) AS Slot
                    FROM UniqueAddresses WHERE CopyNumber = 1
                )
                UPDATE a SET Disabled = 1
                FROM dbo.Addresses a
                WHERE NOT EXISTS (SELECT 1 FROM Ranked r WHERE r.Id = a.Id AND r.Slot <= 6);');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Disabled",
                table: "Addresses");
        }
    }
}
