using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Matchmaking.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261209160100_AddMatches : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Matches",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Mode = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                AcceptDeadline = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                CompletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                Team1Score = table.Column<int>(type: "integer", nullable: true),
                Team2Score = table.Column<int>(type: "integer", nullable: true),
                WinnerTeam = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Matches", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "MatchParticipants",
            columns: table => new
            {
                MatchId = table.Column<Guid>(type: "uuid", nullable: false),
                PlayerId = table.Column<Guid>(type: "uuid", nullable: false),
                Team = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                Accepted = table.Column<bool>(type: "boolean", nullable: true),
                RatingAtStart = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_MatchParticipants", x => new { x.MatchId, x.PlayerId });
                table.ForeignKey(
                    name: "FK_MatchParticipants_Matches_MatchId",
                    column: x => x.MatchId,
                    principalTable: "Matches",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_MatchParticipants_Players_PlayerId",
                    column: x => x.PlayerId,
                    principalTable: "Players",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "RatingChanges",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                PlayerId = table.Column<Guid>(type: "uuid", nullable: false),
                MatchId = table.Column<Guid>(type: "uuid", nullable: false),
                Mode = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                RatingBefore = table.Column<int>(type: "integer", nullable: false),
                RatingAfter = table.Column<int>(type: "integer", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RatingChanges", x => x.Id);
                table.ForeignKey(
                    name: "FK_RatingChanges_Matches_MatchId",
                    column: x => x.MatchId,
                    principalTable: "Matches",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_RatingChanges_Players_PlayerId",
                    column: x => x.PlayerId,
                    principalTable: "Players",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Matches_Status",
            table: "Matches",
            column: "Status");

        migrationBuilder.CreateIndex(
            name: "IX_MatchParticipants_PlayerId",
            table: "MatchParticipants",
            column: "PlayerId");

        migrationBuilder.CreateIndex(
            name: "IX_RatingChanges_MatchId",
            table: "RatingChanges",
            column: "MatchId");

        migrationBuilder.CreateIndex(
            name: "IX_RatingChanges_PlayerId_CreatedAt",
            table: "RatingChanges",
            columns: new[] { "PlayerId", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_RatingChanges_PlayerId_MatchId",
            table: "RatingChanges",
            columns: new[] { "PlayerId", "MatchId" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "MatchParticipants");

        migrationBuilder.DropTable(
            name: "RatingChanges");

        migrationBuilder.DropTable(
            name: "Matches");
    }
}
