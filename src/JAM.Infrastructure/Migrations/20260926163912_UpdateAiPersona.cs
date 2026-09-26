using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JAM.Infrastructure.Migrations;

/// <inheritdoc />
public partial class UpdateAiPersona : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "AvatarColor",
            table: "AiPersonas",
            type: "nvarchar(32)",
            maxLength: 32,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "AvatarKind",
            table: "AiPersonas",
            type: "nvarchar(max)",
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "AvatarValue",
            table: "AiPersonas",
            type: "nvarchar(512)",
            maxLength: 512,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "Origin",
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
            name: "AvatarColor",
            table: "AiPersonas");

        migrationBuilder.DropColumn(
            name: "AvatarKind",
            table: "AiPersonas");

        migrationBuilder.DropColumn(
            name: "AvatarValue",
            table: "AiPersonas");

        migrationBuilder.DropColumn(
            name: "Origin",
            table: "AiPersonas");
    }
}
