using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JAM.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RefactorAiAnalysisStructuredResultAndPersonaVoice : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Insights",
                table: "AiAnalyses");

            migrationBuilder.AddColumn<string>(
                name: "VoiceProfile",
                table: "AiPersonas",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ResultJson",
                table: "AiAnalyses",
                type: "nvarchar(max)",
                maxLength: 20000,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "VoiceProfile",
                table: "AiPersonas");

            migrationBuilder.DropColumn(
                name: "ResultJson",
                table: "AiAnalyses");

            migrationBuilder.AddColumn<string>(
                name: "Insights",
                table: "AiAnalyses",
                type: "nvarchar(max)",
                maxLength: 5000,
                nullable: false,
                defaultValue: "");
        }
    }
}
