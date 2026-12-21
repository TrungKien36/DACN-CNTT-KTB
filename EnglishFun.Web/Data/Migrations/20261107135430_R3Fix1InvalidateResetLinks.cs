using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EnglishFun.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class R3Fix1InvalidateResetLinks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SecurityStampAtIssue",
                table: "PasswordResetTokens",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SecurityStampAtIssue",
                table: "PasswordResetTokens");
        }
    }
}
