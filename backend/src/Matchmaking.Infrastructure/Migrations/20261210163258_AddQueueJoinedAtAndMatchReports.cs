using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Matchmaking.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261210163258_AddQueueJoinedAtAndMatchReports : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTime>(
            name: "QueueJoinedAt",
            table: "MatchParticipants",
            type: "timestamp with time zone",
            nullable: false,
            defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

        migrationBuilder.CreateTable(
            name: "MatchReports",
            columns: table => new
            {
                MatchId = table.Column<Guid>(type: "uuid", nullable: false),
                Team = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                ReportedByPlayerId = table.Column<Guid>(type: "uuid", nullable: false),
                Team1Score = table.Column<int>(type: "integer", nullable: false),
                Team2Score = table.Column<int>(type: "integer", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_MatchReports", x => new { x.MatchId, x.Team });
                table.ForeignKey(
                    name: "FK_MatchReports_Matches_MatchId",
                    column: x => x.MatchId,
                    principalTable: "Matches",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_MatchReports_Players_ReportedByPlayerId",
                    column: x => x.ReportedByPlayerId,
                    principalTable: "Players",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_MatchReports_ReportedByPlayerId",
            table: "MatchReports",
            column: "ReportedByPlayerId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "MatchReports");

        migrationBuilder.DropColumn(
            name: "QueueJoinedAt",
            table: "MatchParticipants");
    }
}
