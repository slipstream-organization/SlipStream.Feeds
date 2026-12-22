using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SlipStream.Feeds.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddRaceResults : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "qualifying_results",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RaceId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<int>(type: "integer", nullable: false),
                    DriverId = table.Column<string>(type: "text", nullable: false),
                    TeamId = table.Column<string>(type: "text", nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    Q1 = table.Column<string>(type: "text", nullable: true),
                    Q2 = table.Column<string>(type: "text", nullable: true),
                    Q3 = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_qualifying_results", x => x.Id);
                    table.ForeignKey(
                        name: "FK_qualifying_results_drivers_DriverId",
                        column: x => x.DriverId,
                        principalTable: "drivers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_qualifying_results_races_RaceId",
                        column: x => x.RaceId,
                        principalTable: "races",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_qualifying_results_teams_TeamId",
                        column: x => x.TeamId,
                        principalTable: "teams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "race_results",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RaceId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<int>(type: "integer", nullable: false),
                    DriverId = table.Column<string>(type: "text", nullable: false),
                    TeamId = table.Column<string>(type: "text", nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: true),
                    Grid = table.Column<int>(type: "integer", nullable: false),
                    Laps = table.Column<int>(type: "integer", nullable: false),
                    Time = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    Points = table.Column<decimal>(type: "numeric", nullable: false),
                    FastestLap = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_race_results", x => x.Id);
                    table.ForeignKey(
                        name: "FK_race_results_drivers_DriverId",
                        column: x => x.DriverId,
                        principalTable: "drivers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_race_results_races_RaceId",
                        column: x => x.RaceId,
                        principalTable: "races",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_race_results_teams_TeamId",
                        column: x => x.TeamId,
                        principalTable: "teams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "seasons",
                columns: table => new
                {
                    Year = table.Column<int>(type: "integer", nullable: false),
                    Rounds = table.Column<int>(type: "integer", nullable: false),
                    RacePoints = table.Column<int[]>(type: "integer[]", nullable: false),
                    SprintPoints = table.Column<int[]>(type: "integer[]", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_seasons", x => x.Year);
                });

            migrationBuilder.CreateIndex(
                name: "IX_qualifying_results_DriverId",
                table: "qualifying_results",
                column: "DriverId");

            migrationBuilder.CreateIndex(
                name: "IX_qualifying_results_RaceId_Kind_DriverId",
                table: "qualifying_results",
                columns: new[] { "RaceId", "Kind", "DriverId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_qualifying_results_TeamId",
                table: "qualifying_results",
                column: "TeamId");

            migrationBuilder.CreateIndex(
                name: "IX_race_results_DriverId",
                table: "race_results",
                column: "DriverId");

            migrationBuilder.CreateIndex(
                name: "IX_race_results_RaceId_Kind_DriverId",
                table: "race_results",
                columns: new[] { "RaceId", "Kind", "DriverId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_race_results_TeamId",
                table: "race_results",
                column: "TeamId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "qualifying_results");

            migrationBuilder.DropTable(
                name: "race_results");

            migrationBuilder.DropTable(
                name: "seasons");
        }
    }
}
