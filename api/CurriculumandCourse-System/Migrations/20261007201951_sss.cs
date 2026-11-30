using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CurriculumandCourse_System.Migrations
{
    /// <inheritdoc />
    public partial class sss : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AspNetRoles",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUsers",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    FullName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ProfileImageUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedUserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    EmailConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SecurityStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumberConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    TwoFactorEnabled = table.Column<bool>(type: "bit", nullable: false),
                    LockoutEnd = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LockoutEnabled = table.Column<bool>(type: "bit", nullable: false),
                    AccessFailedCount = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUsers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ComponentType",
                columns: table => new
                {
                    component_type_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    component_type_name_th = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    sort_order = table.Column<int>(type: "int", nullable: false),
                    is_copy_allowed = table.Column<bool>(type: "bit", nullable: false),
                    is_free_elective = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ComponentType", x => x.component_type_id);
                });

            migrationBuilder.CreateTable(
                name: "Curriculum",
                columns: table => new
                {
                    curriculum_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    curriculum_code = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    curriculum_name_th = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    curriculum_name_en = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    curriculum_year = table.Column<short>(type: "smallint", nullable: false),
                    start_academic_year = table.Column<short>(type: "smallint", nullable: false),
                    council_approval_date = table.Column<DateOnly>(type: "date", nullable: true),
                    degree_level = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    degree_name_th = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    degree_name_en = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    degree_abbr_th = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    degree_abbr_en = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    status = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    description = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Curriculum", x => x.curriculum_id);
                    table.CheckConstraint("CK_Curriculum_DegreeLevel", "[degree_level] IN ('BACHELOR', 'MASTER', 'DOCTORATE')");
                });

            migrationBuilder.CreateTable(
                name: "Lecturer",
                columns: table => new
                {
                    lecturer_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    prefix_th = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    lecturer_name_th = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    lecturer_name_en = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    position = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    academic_rank = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    email = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    phone = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    status = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Lecturer", x => x.lecturer_id);
                });

            migrationBuilder.CreateTable(
                name: "MajorMaster",
                columns: table => new
                {
                    major_master_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    major_code = table.Column<string>(type: "nvarchar(450)", nullable: true),
                    name_th = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    name_en = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    status = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MajorMaster", x => x.major_master_id);
                });

            migrationBuilder.CreateTable(
                name: "AspNetRoleClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RoleId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoleClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetRoleClaims_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetUserClaims_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserLogins",
                columns: table => new
                {
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderKey = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderDisplayName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserLogins", x => new { x.LoginProvider, x.ProviderKey });
                    table.ForeignKey(
                        name: "FK_AspNetUserLogins_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserRoles",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    RoleId = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserRoles", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserTokens",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Value = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserTokens", x => new { x.UserId, x.LoginProvider, x.Name });
                    table.ForeignKey(
                        name: "FK_AspNetUserTokens_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "GroupType",
                columns: table => new
                {
                    group_type_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    group_type_name_th = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    component_type_id = table.Column<int>(type: "int", nullable: false),
                    sort_order = table.Column<int>(type: "int", nullable: false),
                    is_copy_allowed = table.Column<bool>(type: "bit", nullable: false),
                    is_core = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GroupType", x => x.group_type_id);
                    table.ForeignKey(
                        name: "FK_GroupType_ComponentType_component_type_id",
                        column: x => x.component_type_id,
                        principalTable: "ComponentType",
                        principalColumn: "component_type_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CurriculumTransfer",
                columns: table => new
                {
                    curriculum_transfer_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    old_curriculum_id = table.Column<int>(type: "int", nullable: false),
                    new_curriculum_id = table.Column<int>(type: "int", nullable: false),
                    comparison_file_paths = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    status = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CurriculumTransfer", x => x.curriculum_transfer_id);
                    table.ForeignKey(
                        name: "FK_CurriculumTransfer_Curriculum_new_curriculum_id",
                        column: x => x.new_curriculum_id,
                        principalTable: "Curriculum",
                        principalColumn: "curriculum_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CurriculumTransfer_Curriculum_old_curriculum_id",
                        column: x => x.old_curriculum_id,
                        principalTable: "Curriculum",
                        principalColumn: "curriculum_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LecturerQualification",
                columns: table => new
                {
                    qualification_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    lecturer_id = table.Column<int>(type: "int", nullable: false),
                    degree_level = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    degree_name_th = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    degree_name_en = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    major_field_th = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    major_field_en = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    university_name_th = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    university_name_en = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    graduation_year = table.Column<short>(type: "smallint", nullable: false),
                    remark = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LecturerQualification", x => x.qualification_id);
                    table.ForeignKey(
                        name: "FK_LecturerQualification_Lecturer_lecturer_id",
                        column: x => x.lecturer_id,
                        principalTable: "Lecturer",
                        principalColumn: "lecturer_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CourseCategory",
                columns: table => new
                {
                    course_category_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    major_master_id = table.Column<int>(type: "int", nullable: false),
                    name_th = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    name_en = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    sort_order = table.Column<int>(type: "int", nullable: false),
                    status = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseCategory", x => x.course_category_id);
                    table.ForeignKey(
                        name: "FK_CourseCategory_MajorMaster_major_master_id",
                        column: x => x.major_master_id,
                        principalTable: "MajorMaster",
                        principalColumn: "major_master_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Major",
                columns: table => new
                {
                    major_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    curriculum_id = table.Column<int>(type: "int", nullable: false),
                    major_master_id = table.Column<int>(type: "int", nullable: false),
                    major_code = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    major_name_th = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    major_name_en = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    career_file_paths = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    tqf2_file_paths = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    min_total_credits = table.Column<int>(type: "int", nullable: false),
                    status = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    sort_order = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Major", x => x.major_id);
                    table.ForeignKey(
                        name: "FK_Major_Curriculum_curriculum_id",
                        column: x => x.curriculum_id,
                        principalTable: "Curriculum",
                        principalColumn: "curriculum_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Major_MajorMaster_major_master_id",
                        column: x => x.major_master_id,
                        principalTable: "MajorMaster",
                        principalColumn: "major_master_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Course",
                columns: table => new
                {
                    course_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    course_category_id = table.Column<int>(type: "int", nullable: false),
                    course_code = table.Column<string>(type: "nvarchar(450)", nullable: true),
                    course_name_th = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    course_name_en = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    course_year = table.Column<int>(type: "int", nullable: true),
                    credit = table.Column<int>(type: "int", nullable: false),
                    lecture_hours = table.Column<int>(type: "int", nullable: false),
                    practice_hours = table.Column<int>(type: "int", nullable: false),
                    self_study_hours = table.Column<int>(type: "int", nullable: false),
                    description_th = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    description_en = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    status = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    course_type = table.Column<byte>(type: "tinyint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Course", x => x.course_id);
                    table.CheckConstraint("CK_Course_CourseType", "[course_type] IN (0, 1)");
                    table.ForeignKey(
                        name: "FK_Course_CourseCategory_course_category_id",
                        column: x => x.course_category_id,
                        principalTable: "CourseCategory",
                        principalColumn: "course_category_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ComponentGroup",
                columns: table => new
                {
                    component_group_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    major_id = table.Column<int>(type: "int", nullable: false),
                    group_type_id = table.Column<int>(type: "int", nullable: false),
                    min_credits = table.Column<int>(type: "int", nullable: false),
                    sort_order = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ComponentGroup", x => x.component_group_id);
                    table.ForeignKey(
                        name: "FK_ComponentGroup_GroupType_group_type_id",
                        column: x => x.group_type_id,
                        principalTable: "GroupType",
                        principalColumn: "group_type_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ComponentGroup_Major_major_id",
                        column: x => x.major_id,
                        principalTable: "Major",
                        principalColumn: "major_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LecturerMajorRole",
                columns: table => new
                {
                    lecturer_major_role_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    lecturer_id = table.Column<int>(type: "int", nullable: false),
                    major_id = table.Column<int>(type: "int", nullable: false),
                    role_type = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    start_date = table.Column<DateOnly>(type: "date", nullable: false),
                    remark = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    sort_order = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LecturerMajorRole", x => x.lecturer_major_role_id);
                    table.ForeignKey(
                        name: "FK_LecturerMajorRole_Lecturer_lecturer_id",
                        column: x => x.lecturer_id,
                        principalTable: "Lecturer",
                        principalColumn: "lecturer_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_LecturerMajorRole_Major_major_id",
                        column: x => x.major_id,
                        principalTable: "Major",
                        principalColumn: "major_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CourseCodeRequests",
                columns: table => new
                {
                    course_code_request_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    course_id = table.Column<int>(type: "int", nullable: false),
                    requester_unit = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    request_date = table.Column<DateTime>(type: "datetime2", nullable: true),
                    source_detail = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    status = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    remark = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseCodeRequests", x => x.course_code_request_id);
                    table.ForeignKey(
                        name: "FK_CourseCodeRequests_Course_course_id",
                        column: x => x.course_id,
                        principalTable: "Course",
                        principalColumn: "course_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ComponentCourse",
                columns: table => new
                {
                    component_group_id = table.Column<int>(type: "int", nullable: false),
                    course_id = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ComponentCourse", x => new { x.component_group_id, x.course_id });
                    table.ForeignKey(
                        name: "FK_ComponentCourse_ComponentGroup_component_group_id",
                        column: x => x.component_group_id,
                        principalTable: "ComponentGroup",
                        principalColumn: "component_group_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ComponentCourse_Course_course_id",
                        column: x => x.course_id,
                        principalTable: "Course",
                        principalColumn: "course_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ShortCourseTransfer",
                columns: table => new
                {
                    short_course_transfer_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    source_course_id = table.Column<int>(type: "int", nullable: false),
                    component_group_id = table.Column<int>(type: "int", nullable: true),
                    target_course_id = table.Column<int>(type: "int", nullable: false),
                    transfer_credits = table.Column<int>(type: "int", nullable: false),
                    status = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShortCourseTransfer", x => x.short_course_transfer_id);
                    table.ForeignKey(
                        name: "FK_ShortCourseTransfer_ComponentGroup_component_group_id",
                        column: x => x.component_group_id,
                        principalTable: "ComponentGroup",
                        principalColumn: "component_group_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ShortCourseTransfer_Course_source_course_id",
                        column: x => x.source_course_id,
                        principalTable: "Course",
                        principalColumn: "course_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ShortCourseTransfer_Course_target_course_id",
                        column: x => x.target_course_id,
                        principalTable: "Course",
                        principalColumn: "course_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AspNetRoleClaims_RoleId",
                table: "AspNetRoleClaims",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                table: "AspNetRoles",
                column: "NormalizedName",
                unique: true,
                filter: "[NormalizedName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserClaims_UserId",
                table: "AspNetUserClaims",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserLogins_UserId",
                table: "AspNetUserLogins",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserRoles_RoleId",
                table: "AspNetUserRoles",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                table: "AspNetUsers",
                column: "NormalizedEmail");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                table: "AspNetUsers",
                column: "NormalizedUserName",
                unique: true,
                filter: "[NormalizedUserName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ComponentCourse_course_id",
                table: "ComponentCourse",
                column: "course_id");

            migrationBuilder.CreateIndex(
                name: "IX_ComponentGroup_group_type_id",
                table: "ComponentGroup",
                column: "group_type_id");

            migrationBuilder.CreateIndex(
                name: "IX_ComponentGroup_major_id",
                table: "ComponentGroup",
                column: "major_id");

            migrationBuilder.CreateIndex(
                name: "IX_ComponentType_sort_order",
                table: "ComponentType",
                column: "sort_order",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Course_course_category_id",
                table: "Course",
                column: "course_category_id");

            migrationBuilder.CreateIndex(
                name: "IX_Course_course_code_course_year",
                table: "Course",
                columns: new[] { "course_code", "course_year" },
                unique: true,
                filter: "[course_code] IS NOT NULL AND [course_year] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CourseCategory_major_master_id_name_th",
                table: "CourseCategory",
                columns: new[] { "major_master_id", "name_th" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CourseCategory_major_master_id_sort_order",
                table: "CourseCategory",
                columns: new[] { "major_master_id", "sort_order" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CourseCodeRequests_course_id",
                table: "CourseCodeRequests",
                column: "course_id");

            migrationBuilder.CreateIndex(
                name: "IX_CourseCodeRequests_status",
                table: "CourseCodeRequests",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "IX_Curriculum_curriculum_code_curriculum_year",
                table: "Curriculum",
                columns: new[] { "curriculum_code", "curriculum_year" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CurriculumTransfer_new_curriculum_id",
                table: "CurriculumTransfer",
                column: "new_curriculum_id");

            migrationBuilder.CreateIndex(
                name: "IX_CurriculumTransfer_old_curriculum_id_new_curriculum_id",
                table: "CurriculumTransfer",
                columns: new[] { "old_curriculum_id", "new_curriculum_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GroupType_component_type_id_group_type_name_th",
                table: "GroupType",
                columns: new[] { "component_type_id", "group_type_name_th" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GroupType_component_type_id_sort_order",
                table: "GroupType",
                columns: new[] { "component_type_id", "sort_order" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LecturerMajorRole_lecturer_id",
                table: "LecturerMajorRole",
                column: "lecturer_id");

            migrationBuilder.CreateIndex(
                name: "IX_LecturerMajorRole_major_id_sort_order",
                table: "LecturerMajorRole",
                columns: new[] { "major_id", "sort_order" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LecturerQualification_lecturer_id",
                table: "LecturerQualification",
                column: "lecturer_id");

            migrationBuilder.CreateIndex(
                name: "IX_Major_curriculum_id_major_code",
                table: "Major",
                columns: new[] { "curriculum_id", "major_code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Major_curriculum_id_major_master_id",
                table: "Major",
                columns: new[] { "curriculum_id", "major_master_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Major_curriculum_id_sort_order",
                table: "Major",
                columns: new[] { "curriculum_id", "sort_order" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Major_major_master_id",
                table: "Major",
                column: "major_master_id");

            migrationBuilder.CreateIndex(
                name: "IX_MajorMaster_major_code",
                table: "MajorMaster",
                column: "major_code",
                unique: true,
                filter: "[major_code] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ShortCourseTransfer_component_group_id",
                table: "ShortCourseTransfer",
                column: "component_group_id");

            migrationBuilder.CreateIndex(
                name: "IX_ShortCourseTransfer_source_course_id_target_course_id",
                table: "ShortCourseTransfer",
                columns: new[] { "source_course_id", "target_course_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ShortCourseTransfer_target_course_id",
                table: "ShortCourseTransfer",
                column: "target_course_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AspNetRoleClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserLogins");

            migrationBuilder.DropTable(
                name: "AspNetUserRoles");

            migrationBuilder.DropTable(
                name: "AspNetUserTokens");

            migrationBuilder.DropTable(
                name: "ComponentCourse");

            migrationBuilder.DropTable(
                name: "CourseCodeRequests");

            migrationBuilder.DropTable(
                name: "CurriculumTransfer");

            migrationBuilder.DropTable(
                name: "LecturerMajorRole");

            migrationBuilder.DropTable(
                name: "LecturerQualification");

            migrationBuilder.DropTable(
                name: "ShortCourseTransfer");

            migrationBuilder.DropTable(
                name: "AspNetRoles");

            migrationBuilder.DropTable(
                name: "AspNetUsers");

            migrationBuilder.DropTable(
                name: "Lecturer");

            migrationBuilder.DropTable(
                name: "ComponentGroup");

            migrationBuilder.DropTable(
                name: "Course");

            migrationBuilder.DropTable(
                name: "GroupType");

            migrationBuilder.DropTable(
                name: "Major");

            migrationBuilder.DropTable(
                name: "CourseCategory");

            migrationBuilder.DropTable(
                name: "ComponentType");

            migrationBuilder.DropTable(
                name: "Curriculum");

            migrationBuilder.DropTable(
                name: "MajorMaster");
        }
    }
}
