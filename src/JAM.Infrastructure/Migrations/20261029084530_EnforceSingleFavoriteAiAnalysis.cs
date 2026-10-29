using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JAM.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class EnforceSingleFavoriteAiAnalysis : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_AiAnalyses_JournalItemId_UserId",
                table: "AiAnalyses",
                columns: new[] { "JournalItemId", "UserId" },
                unique: true,
                filter: "[IsFavorite] = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AiAnalyses_JournalItemId_UserId",
                table: "AiAnalyses");
        }
    }
}
