using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JAM.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddUserPatternsAndQuotaUsages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "UserPatternQuotaUsages",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedOn = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ModifiedOn = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserPatternQuotaUsages", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "UserPatterns",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Summary = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ConfidenceScore = table.Column<int>(type: "int", nullable: false),
                    FirstSeenOn = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    LastSeenOn = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    EvidenceCount = table.Column<int>(type: "int", nullable: false),
                    PatternKey = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CreatedOn = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ModifiedOn = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserPatterns", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "UserPatternEvidence",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserPatternId = table.Column<int>(type: "int", nullable: false),
                    JournalItemId = table.Column<int>(type: "int", nullable: true),
                    Excerpt = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    SignalType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Strength = table.Column<int>(type: "int", nullable: false),
                    CreatedOn = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ModifiedOn = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserPatternEvidence", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UserPatternEvidence_JournalItems_JournalItemId",
                        column: x => x.JournalItemId,
                        principalTable: "JournalItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_UserPatternEvidence_UserPatterns_UserPatternId",
                        column: x => x.UserPatternId,
                        principalTable: "UserPatterns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_UserPatternEvidence_JournalItemId",
                table: "UserPatternEvidence",
                column: "JournalItemId");

            migrationBuilder.CreateIndex(
                name: "IX_UserPatternEvidence_UserPatternId_CreatedOn",
                table: "UserPatternEvidence",
                columns: new[] { "UserPatternId", "CreatedOn" });

            migrationBuilder.CreateIndex(
                name: "IX_UserPatternEvidence_UserPatternId_JournalItemId",
                table: "UserPatternEvidence",
                columns: new[] { "UserPatternId", "JournalItemId" },
                unique: true,
                filter: "[JournalItemId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_UserPatternQuotaUsages_UserId_CreatedOn",
                table: "UserPatternQuotaUsages",
                columns: new[] { "UserId", "CreatedOn" });

            migrationBuilder.CreateIndex(
                name: "IX_UserPatterns_UserId_PatternKey",
                table: "UserPatterns",
                columns: new[] { "UserId", "PatternKey" },
                unique: true,
                filter: "[Status] <> 'Archived'");

            migrationBuilder.CreateIndex(
                name: "IX_UserPatterns_UserId_Status_LastSeenOn",
                table: "UserPatterns",
                columns: new[] { "UserId", "Status", "LastSeenOn" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "UserPatternEvidence");

            migrationBuilder.DropTable(
                name: "UserPatternQuotaUsages");

            migrationBuilder.DropTable(
                name: "UserPatterns");
        }
    }
}
