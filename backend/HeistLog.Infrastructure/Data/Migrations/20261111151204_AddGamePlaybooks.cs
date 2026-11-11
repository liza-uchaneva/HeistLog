using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HeistLog.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddGamePlaybooks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SheetInstances_GameId",
                table: "SheetInstances");

            migrationBuilder.CreateTable(
                name: "GamePlaybooks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    GameId = table.Column<Guid>(type: "uuid", nullable: false),
                    TemplateId = table.Column<Guid>(type: "uuid", nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GamePlaybooks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GamePlaybooks_Games_GameId",
                        column: x => x.GameId,
                        principalTable: "Games",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_GamePlaybooks_SheetTemplates_TemplateId",
                        column: x => x.TemplateId,
                        principalTable: "SheetTemplates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SheetInstances_GameId_OwnerId",
                table: "SheetInstances",
                columns: new[] { "GameId", "OwnerId" },
                unique: true,
                filter: "\"OwnerType\" = 'character'");

            migrationBuilder.CreateIndex(
                name: "IX_GamePlaybooks_GameId_TemplateId",
                table: "GamePlaybooks",
                columns: new[] { "GameId", "TemplateId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GamePlaybooks_TemplateId",
                table: "GamePlaybooks",
                column: "TemplateId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "GamePlaybooks");

            migrationBuilder.DropIndex(
                name: "IX_SheetInstances_GameId_OwnerId",
                table: "SheetInstances");

            migrationBuilder.CreateIndex(
                name: "IX_SheetInstances_GameId",
                table: "SheetInstances",
                column: "GameId");
        }
    }
}
