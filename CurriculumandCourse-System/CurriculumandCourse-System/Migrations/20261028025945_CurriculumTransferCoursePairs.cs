using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CurriculumandCourse_System.Migrations
{
    /// <inheritdoc />
    public partial class CurriculumTransferCoursePairs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CurriculumTransferCourse",
                columns: table => new
                {
                    curriculum_transfer_course_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    curriculum_transfer_id = table.Column<int>(type: "int", nullable: false),
                    old_course_id = table.Column<int>(type: "int", nullable: false),
                    new_course_id = table.Column<int>(type: "int", nullable: false),
                    note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CurriculumTransferCourse", x => x.curriculum_transfer_course_id);
                    table.ForeignKey(
                        name: "FK_CurriculumTransferCourse_Course_new_course_id",
                        column: x => x.new_course_id,
                        principalTable: "Course",
                        principalColumn: "course_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CurriculumTransferCourse_Course_old_course_id",
                        column: x => x.old_course_id,
                        principalTable: "Course",
                        principalColumn: "course_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CurriculumTransferCourse_CurriculumTransfer_curriculum_transfer_id",
                        column: x => x.curriculum_transfer_id,
                        principalTable: "CurriculumTransfer",
                        principalColumn: "curriculum_transfer_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CurriculumTransferCourse_curriculum_transfer_id_old_course_id_new_course_id",
                table: "CurriculumTransferCourse",
                columns: new[] { "curriculum_transfer_id", "old_course_id", "new_course_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CurriculumTransferCourse_new_course_id",
                table: "CurriculumTransferCourse",
                column: "new_course_id");

            migrationBuilder.CreateIndex(
                name: "IX_CurriculumTransferCourse_old_course_id",
                table: "CurriculumTransferCourse",
                column: "old_course_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CurriculumTransferCourse");
        }
    }
}
