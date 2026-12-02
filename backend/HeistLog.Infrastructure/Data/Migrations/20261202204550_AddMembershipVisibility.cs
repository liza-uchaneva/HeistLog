using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HeistLog.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddMembershipVisibility : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsHiddenFromPlayers",
                table: "FactionMembers",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsHiddenFromPlayers",
                table: "FactionMembers");
        }
    }
}
