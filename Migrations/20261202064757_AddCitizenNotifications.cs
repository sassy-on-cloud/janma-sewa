using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JanmaSewa.Migrations
{
    /// <inheritdoc />
    public partial class AddCitizenNotifications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CitizenNotifications",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    CitizenId = table.Column<string>(type: "TEXT", nullable: false),
                    BirthApplicationId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Type = table.Column<int>(type: "INTEGER", nullable: false),
                    Title = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    Message = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ReadAtUtc = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CitizenNotifications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CitizenNotifications_AspNetUsers_CitizenId",
                        column: x => x.CitizenId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CitizenNotifications_BirthApplications_BirthApplicationId",
                        column: x => x.BirthApplicationId,
                        principalTable: "BirthApplications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CitizenNotifications_BirthApplicationId",
                table: "CitizenNotifications",
                column: "BirthApplicationId");

            migrationBuilder.CreateIndex(
                name: "IX_CitizenNotifications_CitizenId_CreatedAtUtc",
                table: "CitizenNotifications",
                columns: new[] { "CitizenId", "CreatedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CitizenNotifications");
        }
    }
}
