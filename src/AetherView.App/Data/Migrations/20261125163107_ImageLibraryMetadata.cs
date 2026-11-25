using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AetherView.App.Data.Migrations;

/// <inheritdoc />
public partial class _20261125163107_ImageLibraryMetadata : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "ContentHash",
            table: "Images",
            type: "TEXT",
            maxLength: 64,
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "IsEnabled",
            table: "Images",
            type: "INTEGER",
            nullable: false,
            defaultValue: true);

        migrationBuilder.AddColumn<long>(
            name: "LastUsedAt",
            table: "Images",
            type: "INTEGER",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "UsageCount",
            table: "Images",
            type: "INTEGER",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.CreateIndex(
            name: "IX_Images_ContentHash",
            table: "Images",
            column: "ContentHash",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Images_ContentHash",
            table: "Images");

        migrationBuilder.DropColumn(
            name: "ContentHash",
            table: "Images");

        migrationBuilder.DropColumn(
            name: "IsEnabled",
            table: "Images");

        migrationBuilder.DropColumn(
            name: "LastUsedAt",
            table: "Images");

        migrationBuilder.DropColumn(
            name: "UsageCount",
            table: "Images");
    }
}
