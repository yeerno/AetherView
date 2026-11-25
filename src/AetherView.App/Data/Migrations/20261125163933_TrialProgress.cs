using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AetherView.App.Data.Migrations;

/// <inheritdoc />
public partial class _20261125163933_TrialProgress : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "DrawingKey",
            table: "Trials",
            type: "TEXT",
            maxLength: 100,
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "ElapsedSeconds",
            table: "Trials",
            type: "INTEGER",
            nullable: false,
            defaultValue: 0);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "DrawingKey",
            table: "Trials");

        migrationBuilder.DropColumn(
            name: "ElapsedSeconds",
            table: "Trials");
    }
}
