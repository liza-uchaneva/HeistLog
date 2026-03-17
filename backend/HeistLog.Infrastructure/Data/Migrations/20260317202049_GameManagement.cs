using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HeistLog.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class GameManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PlayerInvites_AspNetUsers_CreatedById",
                table: "PlayerInvites");

            migrationBuilder.DropForeignKey(
                name: "FK_PlayerInvites_AspNetUsers_UsedById",
                table: "PlayerInvites");

            migrationBuilder.DropIndex(
                name: "IX_PlayerInvites_CreatedById",
                table: "PlayerInvites");

            migrationBuilder.DropIndex(
                name: "IX_PlayerInvites_UsedById",
                table: "PlayerInvites");

            migrationBuilder.DropColumn(
                name: "CreatedById",
                table: "PlayerInvites");

            migrationBuilder.DropColumn(
                name: "UsedById",
                table: "PlayerInvites");

            migrationBuilder.CreateIndex(
                name: "IX_PlayerInvites_CreatedByUserId",
                table: "PlayerInvites",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_PlayerInvites_UsedByUserId",
                table: "PlayerInvites",
                column: "UsedByUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_PlayerInvites_AspNetUsers_CreatedByUserId",
                table: "PlayerInvites",
                column: "CreatedByUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_PlayerInvites_AspNetUsers_UsedByUserId",
                table: "PlayerInvites",
                column: "UsedByUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PlayerInvites_AspNetUsers_CreatedByUserId",
                table: "PlayerInvites");

            migrationBuilder.DropForeignKey(
                name: "FK_PlayerInvites_AspNetUsers_UsedByUserId",
                table: "PlayerInvites");

            migrationBuilder.DropIndex(
                name: "IX_PlayerInvites_CreatedByUserId",
                table: "PlayerInvites");

            migrationBuilder.DropIndex(
                name: "IX_PlayerInvites_UsedByUserId",
                table: "PlayerInvites");

            migrationBuilder.AddColumn<string>(
                name: "CreatedById",
                table: "PlayerInvites",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UsedById",
                table: "PlayerInvites",
                type: "text",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_PlayerInvites_CreatedById",
                table: "PlayerInvites",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_PlayerInvites_UsedById",
                table: "PlayerInvites",
                column: "UsedById");

            migrationBuilder.AddForeignKey(
                name: "FK_PlayerInvites_AspNetUsers_CreatedById",
                table: "PlayerInvites",
                column: "CreatedById",
                principalTable: "AspNetUsers",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_PlayerInvites_AspNetUsers_UsedById",
                table: "PlayerInvites",
                column: "UsedById",
                principalTable: "AspNetUsers",
                principalColumn: "Id");
        }
    }
}
