using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HeistLog.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddFactionMapPositions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "CrewMapX",
                table: "Games",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "CrewMapY",
                table: "Games",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "MapX",
                table: "GameEntities",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "MapY",
                table: "GameEntities",
                type: "double precision",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CrewMapX",
                table: "Games");

            migrationBuilder.DropColumn(
                name: "CrewMapY",
                table: "Games");

            migrationBuilder.DropColumn(
                name: "MapX",
                table: "GameEntities");

            migrationBuilder.DropColumn(
                name: "MapY",
                table: "GameEntities");
        }
    }
}
