using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CurriculumandCourse_System.Migrations
{
    /// <inheritdoc />
    public partial class LecturerImagePath : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "image_path",
                table: "Lecturer",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "image_path",
                table: "Lecturer");
        }
    }
}
