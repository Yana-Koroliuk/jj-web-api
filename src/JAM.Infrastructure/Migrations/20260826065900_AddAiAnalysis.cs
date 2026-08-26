using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JAM.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddAiAnalysis : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AiAnalyses",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    JournalItemId = table.Column<int>(type: "int", nullable: false),
                    AiPersonaId = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Insights = table.Column<string>(type: "nvarchar(max)", maxLength: 5000, nullable: false),
                    CreatedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ModifiedOn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AiAnalyses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AiAnalyses_AiPersonas_AiPersonaId",
                        column: x => x.AiPersonaId,
                        principalTable: "AiPersonas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AiAnalyses_JournalItems_JournalItemId",
                        column: x => x.JournalItemId,
                        principalTable: "JournalItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AiAnalyses_AiPersonaId",
                table: "AiAnalyses",
                column: "AiPersonaId");

            migrationBuilder.CreateIndex(
                name: "IX_AiAnalyses_JournalItemId",
                table: "AiAnalyses",
                column: "JournalItemId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AiAnalyses");
        }
    }
}
