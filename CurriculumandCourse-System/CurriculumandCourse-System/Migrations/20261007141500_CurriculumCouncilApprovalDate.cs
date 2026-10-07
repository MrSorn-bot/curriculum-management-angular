using CurriculumandCourse_System.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CurriculumandCourse_System.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261007141500_CurriculumCouncilApprovalDate")]
public partial class CurriculumCouncilApprovalDate : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateOnly>(
            name: "council_approval_date",
            table: "Curriculum",
            type: "date",
            nullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "council_approval_date",
            table: "Curriculum");
    }
}