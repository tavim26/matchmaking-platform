using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Matchmaking.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261211195313_AddPlayerReports : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "PlayerReports",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                ReporterId = table.Column<Guid>(type: "uuid", nullable: false),
                ReportedPlayerId = table.Column<Guid>(type: "uuid", nullable: false),
                MatchId = table.Column<Guid>(type: "uuid", nullable: false),
                Category = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PlayerReports", x => x.Id);
                table.ForeignKey(
                    name: "FK_PlayerReports_Matches_MatchId",
                    column: x => x.MatchId,
                    principalTable: "Matches",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_PlayerReports_Players_ReportedPlayerId",
                    column: x => x.ReportedPlayerId,
                    principalTable: "Players",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_PlayerReports_Players_ReporterId",
                    column: x => x.ReporterId,
                    principalTable: "Players",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_PlayerReports_MatchId",
            table: "PlayerReports",
            column: "MatchId");

        migrationBuilder.CreateIndex(
            name: "IX_PlayerReports_ReportedPlayerId_CreatedAt",
            table: "PlayerReports",
            columns: new[] { "ReportedPlayerId", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_PlayerReports_ReporterId_CreatedAt",
            table: "PlayerReports",
            columns: new[] { "ReporterId", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_PlayerReports_ReporterId_ReportedPlayerId_MatchId",
            table: "PlayerReports",
            columns: new[] { "ReporterId", "ReportedPlayerId", "MatchId" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "PlayerReports");
    }
}
