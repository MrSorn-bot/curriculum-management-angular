using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CurriculumandCourse_System.Migrations
{
    /// <summary>
    /// มคอ.2 is one book for the whole curriculum, so move it from Major to Curriculum as a
    /// single file. Each curriculum keeps only the first file of its first major (by sort order)
    /// that had one; files are not merged. Career files stay on Major.
    /// </summary>
    public partial class MoveTqf2FilesToCurriculum : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "tqf2_file_paths",
                table: "Curriculum",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.Sql(@"
UPDATE c
SET c.tqf2_file_paths = x.first_path
FROM Curriculum c
CROSS APPLY (
    SELECT TOP (1)
        LTRIM(RTRIM(LEFT(m.tqf2_file_paths, CHARINDEX('|', m.tqf2_file_paths + '|') - 1))) AS first_path
    FROM Major m
    WHERE m.curriculum_id = c.curriculum_id
      AND LTRIM(RTRIM(ISNULL(m.tqf2_file_paths, ''))) <> ''
    ORDER BY m.sort_order, m.major_id
) x
WHERE x.first_path <> '';");

            migrationBuilder.DropColumn(
                name: "tqf2_file_paths",
                table: "Major");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "tqf2_file_paths",
                table: "Major",
                type: "nvarchar(max)",
                nullable: true);

            // Every major gets its curriculum's มคอ.2 files back.
            migrationBuilder.Sql(@"
UPDATE m
SET m.tqf2_file_paths = c.tqf2_file_paths
FROM Major m
INNER JOIN Curriculum c ON c.curriculum_id = m.curriculum_id;");

            migrationBuilder.DropColumn(
                name: "tqf2_file_paths",
                table: "Curriculum");
        }
    }
}
