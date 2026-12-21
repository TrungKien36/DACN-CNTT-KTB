using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EnglishFun.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAdvancedPlacementAndDailyQuests : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Mode",
                table: "Placements",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "standard");

            migrationBuilder.AddColumn<DateTime>(
                name: "QuestionStartedAtUtc",
                table: "Placements",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "DailyQuestClaims",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DateUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    QuestKey = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    XpReward = table.Column<int>(type: "int", nullable: false),
                    ClaimedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DailyQuestClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DailyQuestClaims_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DailyQuestClaims_UserId_DateUtc",
                table: "DailyQuestClaims",
                columns: new[] { "UserId", "DateUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_DailyQuestClaims_UserId_DateUtc_QuestKey",
                table: "DailyQuestClaims",
                columns: new[] { "UserId", "DateUtc", "QuestKey" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DailyQuestClaims");

            migrationBuilder.DropColumn(
                name: "Mode",
                table: "Placements");

            migrationBuilder.DropColumn(
                name: "QuestionStartedAtUtc",
                table: "Placements");
        }
    }
}
