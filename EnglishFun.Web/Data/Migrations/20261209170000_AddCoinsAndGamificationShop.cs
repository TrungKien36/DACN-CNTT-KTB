using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EnglishFun.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCoinsAndGamificationShop : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ShopPurchaseLogs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ItemKey = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ItemName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    CoinsSpent = table.Column<int>(type: "int", nullable: false),
                    EffectSummary = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    PurchasedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShopPurchaseLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ShopPurchaseLogs_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "UserWallets",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Coins = table.Column<int>(type: "int", nullable: false),
                    StreakFreezes = table.Column<int>(type: "int", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Version = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserWallets", x => x.UserId);
                    table.ForeignKey(
                        name: "FK_UserWallets_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ShopPurchaseLogs_UserId_ItemKey_PurchasedAtUtc",
                table: "ShopPurchaseLogs",
                columns: new[] { "UserId", "ItemKey", "PurchasedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ShopPurchaseLogs_UserId_PurchasedAtUtc",
                table: "ShopPurchaseLogs",
                columns: new[] { "UserId", "PurchasedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ShopPurchaseLogs");

            migrationBuilder.DropTable(
                name: "UserWallets");
        }
    }
}
