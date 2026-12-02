using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HeistLog.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddFactions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "FactionTemplateId",
                table: "Games",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CrewStatus",
                table: "GameEntities",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "FactionMembers",
                columns: table => new
                {
                    FactionId = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FactionMembers", x => new { x.FactionId, x.PersonId });
                    table.ForeignKey(
                        name: "FK_FactionMembers_GameEntities_FactionId",
                        column: x => x.FactionId,
                        principalTable: "GameEntities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_FactionMembers_GameEntities_PersonId",
                        column: x => x.PersonId,
                        principalTable: "GameEntities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "FactionRelationships",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    GameId = table.Column<Guid>(type: "uuid", nullable: false),
                    FromFactionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ToFactionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Value = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FactionRelationships", x => x.Id);
                    table.CheckConstraint("CK_FactionRelationships_NotSelf", "\"FromFactionId\" <> \"ToFactionId\"");
                    table.CheckConstraint("CK_FactionRelationships_Value", "\"Value\" BETWEEN -3 AND 3 AND \"Value\" <> 0");
                    table.ForeignKey(
                        name: "FK_FactionRelationships_GameEntities_FromFactionId",
                        column: x => x.FromFactionId,
                        principalTable: "GameEntities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_FactionRelationships_GameEntities_ToFactionId",
                        column: x => x.ToFactionId,
                        principalTable: "GameEntities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SheetInstances_FactionOwner",
                table: "SheetInstances",
                columns: new[] { "GameId", "OwnerId" },
                unique: true,
                filter: "\"OwnerType\" = 'faction'");

            migrationBuilder.CreateIndex(
                name: "IX_Games_FactionTemplateId",
                table: "Games",
                column: "FactionTemplateId");

            migrationBuilder.CreateIndex(
                name: "IX_FactionMembers_PersonId",
                table: "FactionMembers",
                column: "PersonId");

            migrationBuilder.CreateIndex(
                name: "IX_FactionRelationships_FromFactionId_ToFactionId",
                table: "FactionRelationships",
                columns: new[] { "FromFactionId", "ToFactionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FactionRelationships_ToFactionId",
                table: "FactionRelationships",
                column: "ToFactionId");

            migrationBuilder.AddForeignKey(
                name: "FK_Games_SheetTemplates_FactionTemplateId",
                table: "Games",
                column: "FactionTemplateId",
                principalTable: "SheetTemplates",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Games_SheetTemplates_FactionTemplateId",
                table: "Games");

            migrationBuilder.DropTable(
                name: "FactionMembers");

            migrationBuilder.DropTable(
                name: "FactionRelationships");

            migrationBuilder.DropIndex(
                name: "IX_SheetInstances_FactionOwner",
                table: "SheetInstances");

            migrationBuilder.DropIndex(
                name: "IX_Games_FactionTemplateId",
                table: "Games");

            migrationBuilder.DropColumn(
                name: "FactionTemplateId",
                table: "Games");

            migrationBuilder.DropColumn(
                name: "CrewStatus",
                table: "GameEntities");
        }
    }
}
