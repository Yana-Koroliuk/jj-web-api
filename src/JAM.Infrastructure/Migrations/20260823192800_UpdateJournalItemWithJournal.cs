using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JAM.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class UpdateJournalItemWithJournal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "JournalId",
                table: "JournalItems",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_JournalItems_JournalId",
                table: "JournalItems",
                column: "JournalId");

            migrationBuilder.AddForeignKey(
                name: "FK_JournalItems_Journals_JournalId",
                table: "JournalItems",
                column: "JournalId",
                principalTable: "Journals",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_JournalItems_Journals_JournalId",
                table: "JournalItems");

            migrationBuilder.DropIndex(
                name: "IX_JournalItems_JournalId",
                table: "JournalItems");

            migrationBuilder.DropColumn(
                name: "JournalId",
                table: "JournalItems");
        }
    }
}
