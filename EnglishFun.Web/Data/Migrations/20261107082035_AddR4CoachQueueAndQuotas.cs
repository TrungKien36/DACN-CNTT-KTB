using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EnglishFun.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddR4CoachQueueAndQuotas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CoachJobs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Nonce = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Exam = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    InputText = table.Column<string>(type: "nvarchar(max)", maxLength: 10000, nullable: true),
                    AudioRelativePath = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: true),
                    AudioContentType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    AudioSizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    RetryCount = table.Column<int>(type: "int", nullable: false),
                    LeaseToken = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    LeaseExpiresAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    StartedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CompletedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ErrorMessage = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ResultJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CleanedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Version = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CoachJobs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CoachJobs_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CoachQuotaSlots",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DateUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    SlotIndex = table.Column<int>(type: "int", nullable: false),
                    JobId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReservedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CoachQuotaSlots", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CoachQuotaSlots_CoachJobs_JobId",
                        column: x => x.JobId,
                        principalTable: "CoachJobs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CoachQuotaSlots_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CoachJobs_Status_CreatedAtUtc",
                table: "CoachJobs",
                columns: new[] { "Status", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_CoachJobs_UserId_CreatedAtUtc",
                table: "CoachJobs",
                columns: new[] { "UserId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_CoachJobs_UserId_Nonce",
                table: "CoachJobs",
                columns: new[] { "UserId", "Nonce" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CoachQuotaSlots_JobId",
                table: "CoachQuotaSlots",
                column: "JobId");

            migrationBuilder.CreateIndex(
                name: "IX_CoachQuotaSlots_UserId_DateUtc",
                table: "CoachQuotaSlots",
                columns: new[] { "UserId", "DateUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_CoachQuotaSlots_UserId_DateUtc_SlotIndex",
                table: "CoachQuotaSlots",
                columns: new[] { "UserId", "DateUtc", "SlotIndex" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CoachQuotaSlots");

            migrationBuilder.DropTable(
                name: "CoachJobs");
        }
    }
}
