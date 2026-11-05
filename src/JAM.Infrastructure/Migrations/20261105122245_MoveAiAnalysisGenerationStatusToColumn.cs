using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JAM.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class MoveAiAnalysisGenerationStatusToColumn : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ResultStatus",
                table: "AiAnalyses",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Fallback");

            migrationBuilder.AddCheckConstraint(
                name: "CK_AiAnalyses_ResultJson_IsJson",
                table: "AiAnalyses",
                sql: "ISJSON([ResultJson]) = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_AiAnalyses_ResultJson_IsJson",
                table: "AiAnalyses");

            migrationBuilder.DropColumn(
                name: "ResultStatus",
                table: "AiAnalyses");

        }
    }
}
