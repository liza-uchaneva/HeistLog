using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HeistLog.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class RemoveObserverLinks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ObserverLinks");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ObserverLinks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    GameId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    IsRevoked = table.Column<bool>(type: "boolean", nullable: false),
                    RevokedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Token = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ObserverLinks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ObserverLinks_Games_GameId",
                        column: x => x.GameId,
                        principalTable: "Games",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ObserverLinks_GameId",
                table: "ObserverLinks",
                column: "GameId");

            migrationBuilder.CreateIndex(
                name: "IX_ObserverLinks_Token",
                table: "ObserverLinks",
                column: "Token",
                unique: true);
        }
    }
}
