using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JAM.Infrastructure.Migrations;

/// <inheritdoc />
public partial class RefactorAiPersonaFlattenAvatar : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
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

        migrationBuilder.RenameColumn(
            name: "Origin",
            table: "AiPersonas",
            newName: "Type");

        migrationBuilder.AlterColumn<int>(
            name: "AdoptionCount",
            table: "AiPersonas",
            type: "int",
            nullable: false,
            defaultValue: 0,
            oldClrType: typeof(int),
            oldType: "int");

        migrationBuilder.AddColumn<string>(
            name: "AvatarSource",
            table: "AiPersonas",
            type: "nvarchar(1024)",
            maxLength: 1024,
            nullable: false,
            defaultValue: "");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "AvatarSource",
            table: "AiPersonas");

        migrationBuilder.RenameColumn(
            name: "Type",
            table: "AiPersonas",
            newName: "Origin");

        migrationBuilder.AlterColumn<int>(
            name: "AdoptionCount",
            table: "AiPersonas",
            type: "int",
            nullable: false,
            oldClrType: typeof(int),
            oldType: "int",
            oldDefaultValue: 0);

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
    }
}
