using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CurriculumandCourse_System.Migrations
{
    /// <inheritdoc />
    public partial class MajorCodesBelongToCurriculum : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_MajorMaster_major_code",
                table: "MajorMaster");

            migrationBuilder.AlterColumn<string>(
                name: "major_code",
                table: "MajorMaster",
                type: "nvarchar(450)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.AddColumn<string>(
                name: "major_code",
                table: "Major",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");

            migrationBuilder.Sql("""
                UPDATE major
                SET major_code = UPPER(LTRIM(RTRIM(master.major_code)))
                FROM dbo.Major AS major
                INNER JOIN dbo.MajorMaster AS master
                    ON master.major_master_id = major.major_master_id
                WHERE NULLIF(LTRIM(RTRIM(master.major_code)), '') IS NOT NULL;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_MajorMaster_major_code",
                table: "MajorMaster",
                column: "major_code",
                unique: true,
                filter: "[major_code] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Major_curriculum_id_major_code",
                table: "Major",
                columns: new[] { "curriculum_id", "major_code" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_MajorMaster_major_code",
                table: "MajorMaster");

            migrationBuilder.DropIndex(
                name: "IX_Major_curriculum_id_major_code",
                table: "Major");

            migrationBuilder.DropColumn(
                name: "major_code",
                table: "Major");

            migrationBuilder.AlterColumn<string>(
                name: "major_code",
                table: "MajorMaster",
                type: "nvarchar(450)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(450)",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_MajorMaster_major_code",
                table: "MajorMaster",
                column: "major_code",
                unique: true);
        }
    }
}
