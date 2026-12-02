using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JanmaSewa.Migrations
{
    /// <inheritdoc />
    public partial class AddWardApplicationReviewAndCertificates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ApprovedAtUtc",
                table: "BirthApplications",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ApprovedByUserId",
                table: "BirthApplications",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CertificateIssuedAtUtc",
                table: "BirthApplications",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CertificateIssuedByUserId",
                table: "BirthApplications",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CertificateNumber",
                table: "BirthApplications",
                type: "TEXT",
                maxLength: 48,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AssignedMunicipality",
                table: "AspNetUsers",
                type: "TEXT",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AssignedWardNumber",
                table: "AspNetUsers",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ApplicationReviewNotes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    BirthApplicationId = table.Column<Guid>(type: "TEXT", nullable: false),
                    OfficialUserId = table.Column<string>(type: "TEXT", nullable: false),
                    Note = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApplicationReviewNotes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ApplicationReviewNotes_AspNetUsers_OfficialUserId",
                        column: x => x.OfficialUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ApplicationReviewNotes_BirthApplications_BirthApplicationId",
                        column: x => x.BirthApplicationId,
                        principalTable: "BirthApplications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BirthApplications_ApprovedByUserId",
                table: "BirthApplications",
                column: "ApprovedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_BirthApplications_CertificateIssuedByUserId",
                table: "BirthApplications",
                column: "CertificateIssuedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_BirthApplications_CertificateNumber",
                table: "BirthApplications",
                column: "CertificateNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationReviewNotes_BirthApplicationId",
                table: "ApplicationReviewNotes",
                column: "BirthApplicationId");

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationReviewNotes_OfficialUserId",
                table: "ApplicationReviewNotes",
                column: "OfficialUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_BirthApplications_AspNetUsers_ApprovedByUserId",
                table: "BirthApplications",
                column: "ApprovedByUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_BirthApplications_AspNetUsers_CertificateIssuedByUserId",
                table: "BirthApplications",
                column: "CertificateIssuedByUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_BirthApplications_AspNetUsers_ApprovedByUserId",
                table: "BirthApplications");

            migrationBuilder.DropForeignKey(
                name: "FK_BirthApplications_AspNetUsers_CertificateIssuedByUserId",
                table: "BirthApplications");

            migrationBuilder.DropTable(
                name: "ApplicationReviewNotes");

            migrationBuilder.DropIndex(
                name: "IX_BirthApplications_ApprovedByUserId",
                table: "BirthApplications");

            migrationBuilder.DropIndex(
                name: "IX_BirthApplications_CertificateIssuedByUserId",
                table: "BirthApplications");

            migrationBuilder.DropIndex(
                name: "IX_BirthApplications_CertificateNumber",
                table: "BirthApplications");

            migrationBuilder.DropColumn(
                name: "ApprovedAtUtc",
                table: "BirthApplications");

            migrationBuilder.DropColumn(
                name: "ApprovedByUserId",
                table: "BirthApplications");

            migrationBuilder.DropColumn(
                name: "CertificateIssuedAtUtc",
                table: "BirthApplications");

            migrationBuilder.DropColumn(
                name: "CertificateIssuedByUserId",
                table: "BirthApplications");

            migrationBuilder.DropColumn(
                name: "CertificateNumber",
                table: "BirthApplications");

            migrationBuilder.DropColumn(
                name: "AssignedMunicipality",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "AssignedWardNumber",
                table: "AspNetUsers");
        }
    }
}
