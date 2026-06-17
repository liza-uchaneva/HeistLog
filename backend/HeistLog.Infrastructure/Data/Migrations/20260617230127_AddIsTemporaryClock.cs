using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HeistLog.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddIsTemporaryClock : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsTemporary",
                table: "Clocks",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsTemporary",
                table: "Clocks");
        }
    }
}
