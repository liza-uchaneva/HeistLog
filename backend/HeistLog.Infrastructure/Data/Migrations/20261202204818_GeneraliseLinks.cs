using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HeistLog.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class GeneraliseLinks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Rename in place so existing links (and their ids) survive.
            migrationBuilder.DropForeignKey(name: "FK_FactionLinks_GameEntities_FromFactionId", table: "FactionLinks");
            migrationBuilder.DropForeignKey(name: "FK_FactionLinks_GameEntities_ToFactionId", table: "FactionLinks");
            migrationBuilder.DropCheckConstraint(name: "CK_FactionLinks_NotSelf", table: "FactionLinks");
            migrationBuilder.DropCheckConstraint(name: "CK_FactionLinks_Color", table: "FactionLinks");
            migrationBuilder.DropPrimaryKey(name: "PK_FactionLinks", table: "FactionLinks");

            migrationBuilder.RenameTable(name: "FactionLinks", newName: "EntityLinks");
            migrationBuilder.RenameColumn(name: "FromFactionId", table: "EntityLinks", newName: "FromEntityId");
            migrationBuilder.RenameColumn(name: "ToFactionId", table: "EntityLinks", newName: "ToEntityId");
            migrationBuilder.RenameIndex(name: "IX_FactionLinks_FromFactionId", table: "EntityLinks", newName: "IX_EntityLinks_FromEntityId");
            migrationBuilder.RenameIndex(name: "IX_FactionLinks_ToFactionId", table: "EntityLinks", newName: "IX_EntityLinks_ToEntityId");
            migrationBuilder.RenameIndex(name: "IX_FactionLinks_GameId", table: "EntityLinks", newName: "IX_EntityLinks_GameId");

            migrationBuilder.AddPrimaryKey(name: "PK_EntityLinks", table: "EntityLinks", column: "Id");
            migrationBuilder.AddCheckConstraint(name: "CK_EntityLinks_NotSelf", table: "EntityLinks",
                sql: "\"FromEntityId\" <> \"ToEntityId\"");
            migrationBuilder.AddCheckConstraint(name: "CK_EntityLinks_Color", table: "EntityLinks",
                sql: "\"Color\" IN ('red','amber','green','blue','purple','grey')");
            migrationBuilder.AddForeignKey(name: "FK_EntityLinks_GameEntities_FromEntityId", table: "EntityLinks",
                column: "FromEntityId", principalTable: "GameEntities", principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
            migrationBuilder.AddForeignKey(name: "FK_EntityLinks_GameEntities_ToEntityId", table: "EntityLinks",
                column: "ToEntityId", principalTable: "GameEntities", principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Rename in place so existing links (and their ids) survive.
            migrationBuilder.DropForeignKey(name: "FK_EntityLinks_GameEntities_FromEntityId", table: "EntityLinks");
            migrationBuilder.DropForeignKey(name: "FK_EntityLinks_GameEntities_ToEntityId", table: "EntityLinks");
            migrationBuilder.DropCheckConstraint(name: "CK_EntityLinks_NotSelf", table: "EntityLinks");
            migrationBuilder.DropCheckConstraint(name: "CK_EntityLinks_Color", table: "EntityLinks");
            migrationBuilder.DropPrimaryKey(name: "PK_EntityLinks", table: "EntityLinks");

            migrationBuilder.RenameTable(name: "EntityLinks", newName: "FactionLinks");
            migrationBuilder.RenameColumn(name: "FromEntityId", table: "FactionLinks", newName: "FromFactionId");
            migrationBuilder.RenameColumn(name: "ToEntityId", table: "FactionLinks", newName: "ToFactionId");
            migrationBuilder.RenameIndex(name: "IX_EntityLinks_FromEntityId", table: "FactionLinks", newName: "IX_FactionLinks_FromFactionId");
            migrationBuilder.RenameIndex(name: "IX_EntityLinks_ToEntityId", table: "FactionLinks", newName: "IX_FactionLinks_ToFactionId");
            migrationBuilder.RenameIndex(name: "IX_EntityLinks_GameId", table: "FactionLinks", newName: "IX_FactionLinks_GameId");

            migrationBuilder.AddPrimaryKey(name: "PK_FactionLinks", table: "FactionLinks", column: "Id");
            migrationBuilder.AddCheckConstraint(name: "CK_FactionLinks_NotSelf", table: "FactionLinks",
                sql: "\"FromFactionId\" <> \"ToFactionId\"");
            migrationBuilder.AddCheckConstraint(name: "CK_FactionLinks_Color", table: "FactionLinks",
                sql: "\"Color\" IN ('red','amber','green','blue','purple','grey')");
            migrationBuilder.AddForeignKey(name: "FK_FactionLinks_GameEntities_FromFactionId", table: "FactionLinks",
                column: "FromFactionId", principalTable: "GameEntities", principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
            migrationBuilder.AddForeignKey(name: "FK_FactionLinks_GameEntities_ToFactionId", table: "FactionLinks",
                column: "ToFactionId", principalTable: "GameEntities", principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
