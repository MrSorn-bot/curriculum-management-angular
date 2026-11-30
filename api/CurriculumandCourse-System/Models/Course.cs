using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace CurriculumManagement.Models;

[Table("Course")]
[Index(nameof(CourseCode), nameof(CourseYear), IsUnique = true)]
public class Course
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    [Column("course_id")]
    public int CourseId { get; set; }

    [Column("course_category_id")]
    public int CourseCategoryId { get; set; }
    public CourseCategory CourseCategory { get; set; } = null!;

    [Column("course_code")]
    public string? CourseCode { get; set; }

    [Column("course_name_th")]
    public string CourseNameTh { get; set; } = string.Empty;

    [Column("course_name_en")]
    public string? CourseNameEn { get; set; }

    [Column("course_year")]
    public int? CourseYear { get; set; }

    [Column("credit")]
    public int Credit { get; set; }

    [Column("lecture_hours")]
    public int LectureHours { get; set; }

    [Column("practice_hours")]
    public int PracticeHours { get; set; }

    [Column("self_study_hours")]
    public int SelfStudyHours { get; set; }

    [Column("description_th", TypeName = "nvarchar(max)")]
    public string? DescriptionTh { get; set; }

    [Column("description_en", TypeName = "nvarchar(max)")]
    public string? DescriptionEn { get; set; }

    [Column("status")]
    public string Status { get; set; } = "ACTIVE";

    [Column("course_type", TypeName = "tinyint")]
    public byte CourseType { get; set; }

    public ICollection<ComponentCourse> ComponentCourses { get; set; } = new List<ComponentCourse>();
    public ICollection<CourseCodeRequest> CourseCodeRequests { get; set; } = new List<CourseCodeRequest>();
}
