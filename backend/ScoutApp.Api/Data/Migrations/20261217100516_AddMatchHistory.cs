using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ScoutApp.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddMatchHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "matches",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    external_id = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    season = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    competition = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    match_date = table.Column<DateOnly>(type: "date", nullable: false),
                    match_week = table.Column<int>(type: "integer", nullable: true),
                    home_team_id = table.Column<int>(type: "integer", nullable: false),
                    away_team_id = table.Column<int>(type: "integer", nullable: false),
                    home_score = table.Column<int>(type: "integer", nullable: false),
                    away_score = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_matches", x => x.id);
                    table.ForeignKey(
                        name: "fk_matches_teams_away_team_id",
                        column: x => x.away_team_id,
                        principalTable: "teams",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_matches_teams_home_team_id",
                        column: x => x.home_team_id,
                        principalTable: "teams",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "player_match_stats",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    player_id = table.Column<int>(type: "integer", nullable: false),
                    match_id = table.Column<int>(type: "integer", nullable: false),
                    team_id = table.Column<int>(type: "integer", nullable: false),
                    started = table.Column<bool>(type: "boolean", nullable: false),
                    position = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    minutes = table.Column<int>(type: "integer", nullable: false),
                    goals = table.Column<int>(type: "integer", nullable: false),
                    penalty_goals = table.Column<int>(type: "integer", nullable: false),
                    xg = table.Column<double>(type: "double precision", nullable: false),
                    penalty_xg = table.Column<double>(type: "double precision", nullable: false),
                    shots = table.Column<int>(type: "integer", nullable: false),
                    shots_on_target = table.Column<int>(type: "integer", nullable: false),
                    assists = table.Column<int>(type: "integer", nullable: false),
                    xa = table.Column<double>(type: "double precision", nullable: false),
                    key_passes = table.Column<int>(type: "integer", nullable: false),
                    successful_dribbles = table.Column<int>(type: "integer", nullable: false),
                    progressive_carries = table.Column<int>(type: "integer", nullable: false),
                    passes_into_box = table.Column<int>(type: "integer", nullable: false),
                    crosses = table.Column<int>(type: "integer", nullable: false),
                    crosses_completed = table.Column<int>(type: "integer", nullable: false),
                    ball_losses = table.Column<int>(type: "integer", nullable: false),
                    passes_attempted = table.Column<int>(type: "integer", nullable: false),
                    passes_completed = table.Column<int>(type: "integer", nullable: false),
                    progressive_passes = table.Column<int>(type: "integer", nullable: false),
                    tackles = table.Column<int>(type: "integer", nullable: false),
                    tackles_won = table.Column<int>(type: "integer", nullable: false),
                    interceptions = table.Column<int>(type: "integer", nullable: false),
                    pressures = table.Column<int>(type: "integer", nullable: false),
                    aerials_won = table.Column<int>(type: "integer", nullable: false),
                    aerials_lost = table.Column<int>(type: "integer", nullable: false),
                    clearances = table.Column<int>(type: "integer", nullable: false),
                    blocks = table.Column<int>(type: "integer", nullable: false),
                    ball_recoveries = table.Column<int>(type: "integer", nullable: false),
                    yellow_cards = table.Column<int>(type: "integer", nullable: false),
                    red_cards = table.Column<int>(type: "integer", nullable: false),
                    shots_on_target_faced = table.Column<int>(type: "integer", nullable: false),
                    saves = table.Column<int>(type: "integer", nullable: false),
                    goals_conceded = table.Column<int>(type: "integer", nullable: false),
                    xg_on_target_faced = table.Column<double>(type: "double precision", nullable: false),
                    xg_faced = table.Column<double>(type: "double precision", nullable: false),
                    full_matches = table.Column<int>(type: "integer", nullable: false),
                    clean_sheets = table.Column<int>(type: "integer", nullable: false),
                    claims = table.Column<int>(type: "integer", nullable: false),
                    sweeper_actions = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_player_match_stats", x => x.id);
                    table.ForeignKey(
                        name: "fk_player_match_stats_matches_match_id",
                        column: x => x.match_id,
                        principalTable: "matches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_player_match_stats_players_player_id",
                        column: x => x.player_id,
                        principalTable: "players",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_player_match_stats_teams_team_id",
                        column: x => x.team_id,
                        principalTable: "teams",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_matches_away_team_id",
                table: "matches",
                column: "away_team_id");

            migrationBuilder.CreateIndex(
                name: "ix_matches_external_id",
                table: "matches",
                column: "external_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_matches_home_team_id",
                table: "matches",
                column: "home_team_id");

            migrationBuilder.CreateIndex(
                name: "ix_player_match_stats_match_id",
                table: "player_match_stats",
                column: "match_id");

            migrationBuilder.CreateIndex(
                name: "ix_player_match_stats_player_id_match_id",
                table: "player_match_stats",
                columns: new[] { "player_id", "match_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_player_match_stats_team_id",
                table: "player_match_stats",
                column: "team_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "player_match_stats");

            migrationBuilder.DropTable(
                name: "matches");
        }
    }
}
