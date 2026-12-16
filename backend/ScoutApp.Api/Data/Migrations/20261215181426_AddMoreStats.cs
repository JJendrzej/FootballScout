using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ScoutApp.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddMoreStats : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "detailed_position",
                table: "players",
                type: "character varying(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "aerials_lost",
                table: "player_season_stats",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "aerials_won",
                table: "player_season_stats",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "ball_losses",
                table: "player_season_stats",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "ball_recoveries",
                table: "player_season_stats",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "blocks",
                table: "player_season_stats",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "clearances",
                table: "player_season_stats",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "crosses",
                table: "player_season_stats",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "crosses_completed",
                table: "player_season_stats",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "passes_into_box",
                table: "player_season_stats",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "penalty_goals",
                table: "player_season_stats",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<double>(
                name: "penalty_xg",
                table: "player_season_stats",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<int>(
                name: "progressive_carries",
                table: "player_season_stats",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "red_cards",
                table: "player_season_stats",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "shots_on_target",
                table: "player_season_stats",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "tackles_won",
                table: "player_season_stats",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<double>(
                name: "xa",
                table: "player_season_stats",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<double>(
                name: "xg_faced",
                table: "player_season_stats",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<int>(
                name: "yellow_cards",
                table: "player_season_stats",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "detailed_position",
                table: "players");

            migrationBuilder.DropColumn(
                name: "aerials_lost",
                table: "player_season_stats");

            migrationBuilder.DropColumn(
                name: "aerials_won",
                table: "player_season_stats");

            migrationBuilder.DropColumn(
                name: "ball_losses",
                table: "player_season_stats");

            migrationBuilder.DropColumn(
                name: "ball_recoveries",
                table: "player_season_stats");

            migrationBuilder.DropColumn(
                name: "blocks",
                table: "player_season_stats");

            migrationBuilder.DropColumn(
                name: "clearances",
                table: "player_season_stats");

            migrationBuilder.DropColumn(
                name: "crosses",
                table: "player_season_stats");

            migrationBuilder.DropColumn(
                name: "crosses_completed",
                table: "player_season_stats");

            migrationBuilder.DropColumn(
                name: "passes_into_box",
                table: "player_season_stats");

            migrationBuilder.DropColumn(
                name: "penalty_goals",
                table: "player_season_stats");

            migrationBuilder.DropColumn(
                name: "penalty_xg",
                table: "player_season_stats");

            migrationBuilder.DropColumn(
                name: "progressive_carries",
                table: "player_season_stats");

            migrationBuilder.DropColumn(
                name: "red_cards",
                table: "player_season_stats");

            migrationBuilder.DropColumn(
                name: "shots_on_target",
                table: "player_season_stats");

            migrationBuilder.DropColumn(
                name: "tackles_won",
                table: "player_season_stats");

            migrationBuilder.DropColumn(
                name: "xa",
                table: "player_season_stats");

            migrationBuilder.DropColumn(
                name: "xg_faced",
                table: "player_season_stats");

            migrationBuilder.DropColumn(
                name: "yellow_cards",
                table: "player_season_stats");
        }
    }
}
