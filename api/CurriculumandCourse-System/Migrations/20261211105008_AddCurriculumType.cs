using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CurriculumandCourse_System.Migrations
{
    /// <inheritdoc />
    public partial class AddCurriculumType : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "curriculum_type",
                table: "Curriculum",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "NEW");

            // Existing curriculums carry the type only in their names, e.g. "(หลักสูตรปรับปรุง พ.ศ. 2569)".
            migrationBuilder.Sql(
                "UPDATE [Curriculum] SET [curriculum_type] = 'REVISED' " +
                "WHERE [curriculum_name_th] LIKE N'%ปรับปรุง%' OR [curriculum_name_en] LIKE N'%Revised%';");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Curriculum_CurriculumType",
                table: "Curriculum",
                sql: "[curriculum_type] IN ('NEW', 'REVISED')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Curriculum_CurriculumType",
                table: "Curriculum");

            migrationBuilder.DropColumn(
                name: "curriculum_type",
                table: "Curriculum");
        }
    }
}
