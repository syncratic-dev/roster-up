using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VolleyballApp.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddStructuredGameParticipants : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "GameParticipants",
                type: "character varying(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "Joined");

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAtUtc",
                table: "GameParticipants",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE "GameParticipants"
                SET "UpdatedAtUtc" = "JoinedAtUtc"
                WHERE "UpdatedAtUtc" IS NULL;
                """);

            migrationBuilder.AlterColumn<DateTime>(
                name: "UpdatedAtUtc",
                table: "GameParticipants",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_GameParticipants_GameId",
                table: "GameParticipants",
                column: "GameId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_GameParticipants_GameId",
                table: "GameParticipants");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "GameParticipants");

            migrationBuilder.DropColumn(
                name: "UpdatedAtUtc",
                table: "GameParticipants");
        }
    }
}
