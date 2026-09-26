using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JAM.Infrastructure.Migrations;

/// <inheritdoc />
public partial class AddVisibilityAndAdoptionCountToAiPersonas : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "AdoptionCount",
            table: "AiPersonas",
            type: "int",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<string>(
            name: "Visibility",
            table: "AiPersonas",
            type: "nvarchar(20)",
            maxLength: 20,
            nullable: false,
            defaultValue: "");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "AdoptionCount",
            table: "AiPersonas");

        migrationBuilder.DropColumn(
            name: "Visibility",
            table: "AiPersonas");
    }
}
