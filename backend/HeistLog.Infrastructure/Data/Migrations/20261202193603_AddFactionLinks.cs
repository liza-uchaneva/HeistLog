using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HeistLog.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddFactionLinks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FactionLinks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    GameId = table.Column<Guid>(type: "uuid", nullable: false),
                    FromFactionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ToFactionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Label = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Color = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    IsMutual = table.Column<bool>(type: "boolean", nullable: false),
                    IsHiddenFromPlayers = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FactionLinks", x => x.Id);
                    table.CheckConstraint("CK_FactionLinks_Color", "\"Color\" IN ('red','amber','green','blue','purple','grey')");
                    table.CheckConstraint("CK_FactionLinks_NotSelf", "\"FromFactionId\" <> \"ToFactionId\"");
                    table.ForeignKey(
                        name: "FK_FactionLinks_GameEntities_FromFactionId",
                        column: x => x.FromFactionId,
                        principalTable: "GameEntities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_FactionLinks_GameEntities_ToFactionId",
                        column: x => x.ToFactionId,
                        principalTable: "GameEntities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FactionLinks_FromFactionId",
                table: "FactionLinks",
                column: "FromFactionId");

            migrationBuilder.CreateIndex(
                name: "IX_FactionLinks_GameId",
                table: "FactionLinks",
                column: "GameId");

            migrationBuilder.CreateIndex(
                name: "IX_FactionLinks_ToFactionId",
                table: "FactionLinks",
                column: "ToFactionId");

            // Keep what the GM already entered: each −3..+3 relationship becomes a text link
            // named after its status, red when negative and green when positive.
            migrationBuilder.Sql("""
                INSERT INTO "FactionLinks"
                    ("Id", "GameId", "FromFactionId", "ToFactionId", "Label", "Color", "IsMutual", "IsHiddenFromPlayers", "CreatedAt")
                SELECT "Id", "GameId", "FromFactionId", "ToFactionId",
                    CASE "Value" WHEN -3 THEN 'At war' WHEN -2 THEN 'Hostile' WHEN -1 THEN 'Unfriendly'
                                 WHEN 1 THEN 'Helpful' WHEN 2 THEN 'Friendly' ELSE 'Allied' END,
                    CASE WHEN "Value" < 0 THEN 'red' ELSE 'green' END,
                    FALSE, FALSE, now()
                FROM "FactionRelationships";
                """);

            migrationBuilder.DropTable(
                name: "FactionRelationships");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Lossy: links are dropped, the old table comes back empty.
            migrationBuilder.DropTable(
                name: "FactionLinks");

            migrationBuilder.CreateTable(
                name: "FactionRelationships",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FromFactionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ToFactionId = table.Column<Guid>(type: "uuid", nullable: false),
                    GameId = table.Column<Guid>(type: "uuid", nullable: false),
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
                name: "IX_FactionRelationships_FromFactionId_ToFactionId",
                table: "FactionRelationships",
                columns: new[] { "FromFactionId", "ToFactionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FactionRelationships_ToFactionId",
                table: "FactionRelationships",
                column: "ToFactionId");
        }
    }
}
