using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EnglishFun.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCoachTopicsAndTopicLink : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "TopicId",
                table: "CoachJobs",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CoachTopics",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Exam = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Prompt = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    SuggestedOutlineJson = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    TimeLimitMinutes = table.Column<int>(type: "int", nullable: false),
                    MinWords = table.Column<int>(type: "int", nullable: false),
                    MaxWords = table.Column<int>(type: "int", nullable: false),
                    Order = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CoachTopics", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CoachTopics_Kind_Exam_Order",
                table: "CoachTopics",
                columns: new[] { "Kind", "Exam", "Order" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CoachTopics");

            migrationBuilder.DropColumn(
                name: "TopicId",
                table: "CoachJobs");
        }
    }
}
