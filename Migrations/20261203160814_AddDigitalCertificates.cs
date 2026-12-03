using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JanmaSewa.Migrations
{
    /// <inheritdoc />
    public partial class AddDigitalCertificates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Certificates",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    BirthApplicationId = table.Column<Guid>(type: "TEXT", nullable: false),
                    CertificateNumber = table.Column<string>(type: "TEXT", maxLength: 48, nullable: false),
                    IssuedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    IssuedByUserId = table.Column<string>(type: "TEXT", nullable: false),
                    IssuingAuthorityDesignation = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    Status = table.Column<int>(type: "INTEGER", nullable: false),
                    RevokedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: true),
                    RevokedByUserId = table.Column<string>(type: "TEXT", nullable: true),
                    RevocationReason = table.Column<string>(type: "TEXT", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Certificates", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Certificates_AspNetUsers_IssuedByUserId",
                        column: x => x.IssuedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Certificates_AspNetUsers_RevokedByUserId",
                        column: x => x.RevokedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Certificates_BirthApplications_BirthApplicationId",
                        column: x => x.BirthApplicationId,
                        principalTable: "BirthApplications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Certificates_BirthApplicationId",
                table: "Certificates",
                column: "BirthApplicationId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Certificates_CertificateNumber",
                table: "Certificates",
                column: "CertificateNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Certificates_IssuedByUserId",
                table: "Certificates",
                column: "IssuedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Certificates_RevokedByUserId",
                table: "Certificates",
                column: "RevokedByUserId");

            migrationBuilder.Sql(
                """
                INSERT INTO "Certificates"
                    ("Id", "BirthApplicationId", "CertificateNumber", "IssuedAtUtc", "IssuedByUserId",
                     "IssuingAuthorityDesignation", "Status", "RevokedAtUtc", "RevokedByUserId", "RevocationReason")
                SELECT
                    upper(substr(hex(randomblob(16)), 1, 8) || '-' ||
                          substr(hex(randomblob(16)), 1, 4) || '-' ||
                          substr(hex(randomblob(16)), 1, 4) || '-' ||
                          substr(hex(randomblob(16)), 1, 4) || '-' ||
                          substr(hex(randomblob(16)), 1, 12)),
                    "Id",
                    "CertificateNumber",
                    "CertificateIssuedAtUtc",
                    "CertificateIssuedByUserId",
                    'Demonstration authority',
                    0,
                    NULL,
                    NULL,
                    NULL
                FROM "BirthApplications"
                WHERE "CertificateNumber" IS NOT NULL
                  AND "CertificateIssuedAtUtc" IS NOT NULL
                  AND "CertificateIssuedByUserId" IS NOT NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Certificates");
        }
    }
}
