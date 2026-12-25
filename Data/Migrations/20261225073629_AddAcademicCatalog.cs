using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace _2627_2221050255_BaiThi.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAcademicCatalog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "CreatedAt",
                table: "Faculties",
                type: "TEXT",
                nullable: false,
                defaultValueSql: "CURRENT_TIMESTAMP");

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "Faculties",
                type: "TEXT",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "Faculties",
                type: "INTEGER",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<int>(
                name: "AdmissionYearId",
                table: "Classes",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "Classes",
                type: "TEXT",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "Classes",
                type: "INTEGER",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<int>(
                name: "MajorId",
                table: "Classes",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AdmissionYears",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    YearCode = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    YearName = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    EnrollmentYear = table.Column<int>(type: "INTEGER", nullable: true),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: true),
                    IsSample = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AdmissionYears", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Majors",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    MajorCode = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    MajorName = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    FacultyId = table.Column<int>(type: "INTEGER", nullable: false),
                    Description = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Majors", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Majors_Faculties_FacultyId",
                        column: x => x.FacultyId,
                        principalTable: "Faculties",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Classes_AdmissionYearId",
                table: "Classes",
                column: "AdmissionYearId");

            migrationBuilder.CreateIndex(
                name: "IX_Classes_MajorId_AdmissionYearId_IsActive",
                table: "Classes",
                columns: new[] { "MajorId", "AdmissionYearId", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionYears_YearCode",
                table: "AdmissionYears",
                column: "YearCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Majors_FacultyId_IsActive",
                table: "Majors",
                columns: new[] { "FacultyId", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_Majors_MajorCode",
                table: "Majors",
                column: "MajorCode",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Classes_AdmissionYears_AdmissionYearId",
                table: "Classes",
                column: "AdmissionYearId",
                principalTable: "AdmissionYears",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Classes_Majors_MajorId",
                table: "Classes",
                column: "MajorId",
                principalTable: "Majors",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Classes_AdmissionYears_AdmissionYearId",
                table: "Classes");

            migrationBuilder.DropForeignKey(
                name: "FK_Classes_Majors_MajorId",
                table: "Classes");

            migrationBuilder.DropTable(
                name: "AdmissionYears");

            migrationBuilder.DropTable(
                name: "Majors");

            migrationBuilder.DropIndex(
                name: "IX_Classes_AdmissionYearId",
                table: "Classes");

            migrationBuilder.DropIndex(
                name: "IX_Classes_MajorId_AdmissionYearId_IsActive",
                table: "Classes");

            migrationBuilder.DropColumn(
                name: "CreatedAt",
                table: "Faculties");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "Faculties");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "Faculties");

            migrationBuilder.DropColumn(
                name: "AdmissionYearId",
                table: "Classes");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "Classes");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "Classes");

            migrationBuilder.DropColumn(
                name: "MajorId",
                table: "Classes");
        }
    }
}
