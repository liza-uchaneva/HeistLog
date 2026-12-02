using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HeistLog.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class PeopleOnMap : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsOnMap",
                table: "GameEntities",
                type: "boolean",
                nullable: true);

            // Shared TPH column: existing people get an explicit false (Person.IsOnMap is a non-null bool).
            migrationBuilder.Sql("UPDATE \"GameEntities\" SET \"IsOnMap\" = FALSE WHERE \"EntityType\" = 'Person';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsOnMap",
                table: "GameEntities");
        }
    }
}
