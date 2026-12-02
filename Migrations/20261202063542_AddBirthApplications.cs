using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JanmaSewa.Migrations
{
    /// <inheritdoc />
    public partial class AddBirthApplications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "BirthApplications",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ReferenceNumber = table.Column<string>(type: "TEXT", maxLength: 48, nullable: true),
                    CitizenId = table.Column<string>(type: "TEXT", nullable: false),
                    ChildFullName = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    DateOfBirth = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    Gender = table.Column<int>(type: "INTEGER", nullable: false),
                    BirthType = table.Column<int>(type: "INTEGER", nullable: false),
                    PlaceOfBirth = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    HealthInstitutionName = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    FatherFullName = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    FatherCitizenshipNumber = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    FatherPhoneNumber = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    FatherPermanentAddress = table.Column<string>(type: "TEXT", maxLength: 250, nullable: false),
                    MotherFullName = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    MotherCitizenshipNumber = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    MotherPhoneNumber = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    MotherPermanentAddress = table.Column<string>(type: "TEXT", maxLength: 250, nullable: false),
                    Municipality = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    WardNumber = table.Column<int>(type: "INTEGER", nullable: false),
                    ApplicantRelationship = table.Column<int>(type: "INTEGER", nullable: false),
                    ApplicantPhoneNumber = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    ApplicantEmail = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                    CurrentAddress = table.Column<string>(type: "TEXT", maxLength: 250, nullable: false),
                    Status = table.Column<int>(type: "INTEGER", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    SubmittedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BirthApplications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BirthApplications_AspNetUsers_CitizenId",
                        column: x => x.CitizenId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ApplicationStatusHistory",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    BirthApplicationId = table.Column<Guid>(type: "TEXT", nullable: false),
                    PreviousStatus = table.Column<int>(type: "INTEGER", nullable: true),
                    Status = table.Column<int>(type: "INTEGER", nullable: false),
                    ChangedByUserId = table.Column<string>(type: "TEXT", nullable: false),
                    ChangedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Note = table.Column<string>(type: "TEXT", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApplicationStatusHistory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ApplicationStatusHistory_AspNetUsers_ChangedByUserId",
                        column: x => x.ChangedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ApplicationStatusHistory_BirthApplications_BirthApplicationId",
                        column: x => x.BirthApplicationId,
                        principalTable: "BirthApplications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UploadedDocuments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    BirthApplicationId = table.Column<Guid>(type: "TEXT", nullable: false),
                    DocumentType = table.Column<int>(type: "INTEGER", nullable: false),
                    StoredFileName = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                    ContentType = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    FileSizeBytes = table.Column<long>(type: "INTEGER", nullable: false),
                    UploadedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UploadedDocuments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UploadedDocuments_BirthApplications_BirthApplicationId",
                        column: x => x.BirthApplicationId,
                        principalTable: "BirthApplications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationStatusHistory_BirthApplicationId",
                table: "ApplicationStatusHistory",
                column: "BirthApplicationId");

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationStatusHistory_ChangedByUserId",
                table: "ApplicationStatusHistory",
                column: "ChangedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_BirthApplications_CitizenId",
                table: "BirthApplications",
                column: "CitizenId");

            migrationBuilder.CreateIndex(
                name: "IX_BirthApplications_ReferenceNumber",
                table: "BirthApplications",
                column: "ReferenceNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UploadedDocuments_BirthApplicationId",
                table: "UploadedDocuments",
                column: "BirthApplicationId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ApplicationStatusHistory");

            migrationBuilder.DropTable(
                name: "UploadedDocuments");

            migrationBuilder.DropTable(
                name: "BirthApplications");
        }
    }
}
