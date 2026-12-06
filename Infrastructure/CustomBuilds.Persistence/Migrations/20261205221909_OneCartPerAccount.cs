using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CustomBuilds.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class OneCartPerAccount : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DECLARE @Duplicates TABLE (
                    [CartId] nvarchar(32) PRIMARY KEY,
                    [KeptCartId] nvarchar(32) NOT NULL
                );

                WITH [RankedCarts] AS (
                    SELECT [Id],
                        FIRST_VALUE([Id]) OVER (
                            PARTITION BY [AccountId]
                            ORDER BY CASE WHEN [Id] = LOWER(REPLACE(CONVERT(varchar(36), [AccountId]), '-', ''))
                                          THEN 0 ELSE 1 END, [Id]
                        ) AS [KeptCartId]
                    FROM [Carts]
                )
                INSERT INTO @Duplicates ([CartId], [KeptCartId])
                SELECT [Id], [KeptCartId] FROM [RankedCarts] WHERE [Id] <> [KeptCartId];

                UPDATE item SET [CartId] = duplicate.[KeptCartId]
                FROM [CartItems] AS item
                INNER JOIN @Duplicates AS duplicate ON duplicate.[CartId] = item.[CartId];

                DELETE cart FROM [Carts] AS cart
                INNER JOIN @Duplicates AS duplicate ON duplicate.[CartId] = cart.[Id];
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Carts_AccountId",
                table: "Carts",
                column: "AccountId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Carts_AccountId",
                table: "Carts");
        }
    }
}
