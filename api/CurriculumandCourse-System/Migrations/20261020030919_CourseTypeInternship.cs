using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CurriculumandCourse_System.Migrations
{
    /// <inheritdoc />
    public partial class CourseTypeInternship : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Course_CourseType",
                table: "Course");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Course_CourseType",
                table: "Course",
                sql: "[course_type] IN (0, 1, 2)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Course_CourseType",
                table: "Course");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Course_CourseType",
                table: "Course",
                sql: "[course_type] IN (0, 1)");
        }
    }
}
