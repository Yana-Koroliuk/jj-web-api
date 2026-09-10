using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JAM.Infrastructure.Migrations;

/// <inheritdoc />
public partial class UpdateJournal : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "CK_JournalItem_Mood",
            table: "JournalItems");

        migrationBuilder.RenameColumn(
            name: "Content",
            table: "JournalItems",
            newName: "ContentPlain");

        migrationBuilder.AddColumn<string>(
            name: "Color",
            table: "Tags",
            type: "nvarchar(7)",
            maxLength: 7,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "Color",
            table: "Journals",
            type: "nvarchar(7)",
            maxLength: 7,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "ContentJson",
            table: "JournalItems",
            type: "nvarchar(max)",
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddCheckConstraint(
            name: "CK_JournalItem_Mood",
            table: "JournalItems",
            sql: "[Mood] IS NULL OR ([Mood] >= 0 AND [Mood] <= 5)");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "CK_JournalItem_Mood",
            table: "JournalItems");

        migrationBuilder.DropColumn(
            name: "Color",
            table: "Tags");

        migrationBuilder.DropColumn(
            name: "Color",
            table: "Journals");

        migrationBuilder.DropColumn(
            name: "ContentJson",
            table: "JournalItems");

        migrationBuilder.RenameColumn(
            name: "ContentPlain",
            table: "JournalItems",
            newName: "Content");

        migrationBuilder.AddCheckConstraint(
            name: "CK_JournalItem_Mood",
            table: "JournalItems",
            sql: "[Mood] IS NULL OR ([Mood] >= 0 AND [Mood] <= 10)");
    }
}
