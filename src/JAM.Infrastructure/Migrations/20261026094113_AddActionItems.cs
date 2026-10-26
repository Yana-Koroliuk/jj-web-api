using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JAM.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddActionItems : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ActionItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    JournalItemId = table.Column<int>(type: "int", nullable: false),
                    Content = table.Column<string>(type: "nvarchar(max)", maxLength: 5000, nullable: false),
                    IsCompleted = table.Column<bool>(type: "bit", nullable: false),
                    AiAnalysisId = table.Column<int>(type: "int", nullable: false),
                    RecommendationIndex = table.Column<int>(type: "int", nullable: false),
                    CreatedOn = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ModifiedOn = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ActionItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ActionItems_AiAnalyses_AiAnalysisId",
                        column: x => x.AiAnalysisId,
                        principalTable: "AiAnalyses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ActionItems_JournalItems_JournalItemId",
                        column: x => x.JournalItemId,
                        principalTable: "JournalItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ActionItems_AiAnalysisId",
                table: "ActionItems",
                column: "AiAnalysisId");

            migrationBuilder.CreateIndex(
                name: "IX_ActionItems_JournalItemId",
                table: "ActionItems",
                column: "JournalItemId");

            migrationBuilder.CreateIndex(
                name: "IX_ActionItems_UserId_AiAnalysisId_RecommendationIndex",
                table: "ActionItems",
                columns: new[] { "UserId", "AiAnalysisId", "RecommendationIndex" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ActionItems_UserId_JournalItemId",
                table: "ActionItems",
                columns: new[] { "UserId", "JournalItemId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ActionItems");
        }
    }
}
