using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AetherView.App.Data.Migrations;

/// <inheritdoc />
public partial class _20261125174902_ProjectEventType : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "EventType",
            table: "Projects",
            type: "TEXT",
            maxLength: 64,
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "EventType",
            table: "Projects");
    }
}
