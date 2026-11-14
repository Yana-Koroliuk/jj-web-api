using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JAM.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddOverviewQueryIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_JournalItems_UserId_CreatedOn",
                table: "JournalItems",
                columns: new[] { "UserId", "CreatedOn" });

            migrationBuilder.CreateIndex(
                name: "IX_AiAnalyses_UserId_CreatedOn",
                table: "AiAnalyses",
                columns: new[] { "UserId", "CreatedOn" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_JournalItems_UserId_CreatedOn",
                table: "JournalItems");

            migrationBuilder.DropIndex(
                name: "IX_AiAnalyses_UserId_CreatedOn",
                table: "AiAnalyses");
        }
    }
}
