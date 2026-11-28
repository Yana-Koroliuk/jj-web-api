using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JAM.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddRagDocumentIndexState : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RagDocumentIndexStates",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DocumentKey = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: false),
                    SourceKind = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    SourceId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ContentHash = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    EmbeddingModelName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    EmbeddingDimensions = table.Column<int>(type: "int", nullable: false),
                    LastIndexedOn = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedOn = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ModifiedOn = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RagDocumentIndexStates", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RagDocumentIndexStates_UserId_DocumentKey",
                table: "RagDocumentIndexStates",
                columns: new[] { "UserId", "DocumentKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RagDocumentIndexStates_UserId_SourceKind_SourceId",
                table: "RagDocumentIndexStates",
                columns: new[] { "UserId", "SourceKind", "SourceId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RagDocumentIndexStates");
        }
    }
}
