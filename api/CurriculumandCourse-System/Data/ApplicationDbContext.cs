using CurriculumManagement.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace CurriculumandCourse_System.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // ค่าเวลาที่บันทึกด้วย DateTime.UtcNow จะถูกอ่านกลับจาก SQL Server เป็น Kind=Unspecified
            // แล้ว serialize ออกไปโดยไม่มี "Z" ทำให้ client (UTC+7) แสดงเวลาคลาด 7 ชั่วโมง
            // ระบุให้ชัดว่าเป็น UTC (ไม่เปลี่ยน schema ไม่ต้องมี migration)
            // RequestDate ของ CourseCodeRequest เป็น "วันที่" ที่ผู้ใช้กรอก ไม่ใช่เวลา UTC จึงไม่แปลง
            var utc = new ValueConverter<DateTime, DateTime>(
                value => value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : value,
                value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
            builder.Entity<ApplicationUser>().Property(x => x.CreatedAt).HasConversion(utc);
            builder.Entity<ApplicationUser>().Property(x => x.UpdatedAt).HasConversion(utc);

            builder.Entity<Curriculum>()
                .ToTable(t =>
                {
                    t.HasCheckConstraint(
                        "CK_Curriculum_DegreeLevel",
                        "[degree_level] IN ('BACHELOR', 'MASTER', 'DOCTORATE')");
                    t.HasCheckConstraint(
                        "CK_Curriculum_CurriculumType",
                        "[curriculum_type] IN ('NEW', 'REVISED')");
                });

            builder.Entity<Course>()
                .HasOne(x => x.CourseCategory)
                .WithMany(x => x.Courses)
                .HasForeignKey(x => x.CourseCategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<CourseCategory>()
                .HasOne(x => x.MajorMaster)
                .WithMany(x => x.CourseCategories)
                .HasForeignKey(x => x.MajorMasterId)
                .OnDelete(DeleteBehavior.Restrict);
            builder.Entity<CourseCategory>()
                .HasIndex(x => new { x.MajorMasterId, x.NameTh })
                .IsUnique();
            builder.Entity<CourseCategory>()
                .HasIndex(x => new { x.MajorMasterId, x.SortOrder })
                .IsUnique();
            builder.Entity<MajorMaster>()
                .HasIndex(x => x.MajorCode)
                .IsUnique()
                .HasFilter("[major_code] IS NOT NULL");

            builder.Entity<Course>()
                .ToTable(t => t.HasCheckConstraint("CK_Course_CourseType", "[course_type] IN (0, 1, 2)"));

            builder.Entity<CourseCodeRequest>()
                .HasOne(x => x.Course)
                .WithMany(x => x.CourseCodeRequests)
                .HasForeignKey(x => x.CourseId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<CourseCodeRequest>().HasIndex(x => x.CourseId);
            builder.Entity<CourseCodeRequest>().HasIndex(x => x.Status);
            builder.Entity<ComponentType>()
                .HasIndex(x => x.SortOrder)
                .IsUnique();

            builder.Entity<GroupType>()
                .HasOne(x => x.ComponentType)
                .WithMany(x => x.GroupTypes)
                .HasForeignKey(x => x.ComponentTypeId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<GroupType>()
                .HasIndex(x => new
                {
                    x.ComponentTypeId,
                    x.GroupTypeNameTh
                })
                .IsUnique();

            builder.Entity<GroupType>()
                .HasIndex(x => new
                {
                    x.ComponentTypeId,
                    x.SortOrder
                })
                .IsUnique();

            builder.Entity<Major>()
                .HasOne(x => x.Curriculum)
                .WithMany(x => x.Majors)
                .HasForeignKey(x => x.CurriculumId)
                .OnDelete(DeleteBehavior.Restrict);
            builder.Entity<Major>()
                .HasOne(x => x.MajorMaster)
                .WithMany(x => x.Majors)
                .HasForeignKey(x => x.MajorMasterId)
                .OnDelete(DeleteBehavior.Restrict);
            builder.Entity<Major>()
                .HasIndex(x => new { x.CurriculumId, x.MajorMasterId })
                .IsUnique();
            builder.Entity<Major>()
                .HasIndex(x => new { x.CurriculumId, x.MajorCode })
                .IsUnique();
            builder.Entity<Major>()
                .HasIndex(x => new { x.CurriculumId, x.SortOrder })
                .IsUnique();

            builder.Entity<ComponentGroup>()
                .HasOne(x => x.Major)
                .WithMany(x => x.ComponentGroups)
                .HasForeignKey(x => x.MajorId)
                .OnDelete(DeleteBehavior.Restrict);

            // ComponentGroup scope includes GroupType.ComponentTypeId; SQL Server cannot enforce that
            // derived relationship with a plain index, so ordering is enforced transactionally in the service.

            builder.Entity<ComponentCourse>()
                .HasKey(x => new { x.ComponentGroupId, x.CourseId });

            builder.Entity<CurriculumTransfer>()
                .HasOne(x => x.OldCurriculum)
                .WithMany()
                .HasForeignKey(x => x.OldCurriculumId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<CurriculumTransfer>()
                .HasOne(x => x.NewCurriculum)
                .WithMany()
                .HasForeignKey(x => x.NewCurriculumId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<CurriculumTransfer>()
                .HasIndex(x => new { x.OldCurriculumId, x.NewCurriculumId })
                .IsUnique();

            builder.Entity<CurriculumTransferCourse>()
                .HasOne(x => x.CurriculumTransfer)
                .WithMany(x => x.CoursePairs)
                .HasForeignKey(x => x.CurriculumTransferId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<CurriculumTransferCourse>()
                .HasOne(x => x.OldCourse)
                .WithMany()
                .HasForeignKey(x => x.OldCourseId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<CurriculumTransferCourse>()
                .HasOne(x => x.NewCourse)
                .WithMany()
                .HasForeignKey(x => x.NewCourseId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<CurriculumTransferCourse>()
                .HasIndex(x => new { x.CurriculumTransferId, x.OldCourseId, x.NewCourseId })
                .IsUnique();

            builder.Entity<ShortCourseTransfer>()
                .HasOne(x => x.SourceCourse)
                .WithMany()
                .HasForeignKey(x => x.SourceCourseId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ShortCourseTransfer>()
                .HasOne(x => x.TargetCourse)
                .WithMany()
                .HasForeignKey(x => x.TargetCourseId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ShortCourseTransfer>()
                .HasOne(x => x.ComponentGroup)
                .WithMany()
                .HasForeignKey(x => x.ComponentGroupId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ShortCourseTransfer>()
                .HasIndex(x => new { x.SourceCourseId, x.TargetCourseId })
                .IsUnique();

            builder.Entity<LecturerMajorRole>()
                .HasIndex(x => new { x.MajorId, x.SortOrder })
                .IsUnique();
        }

        public DbSet<ApplicationUser> ApplicationUsers { get; set; }
        public DbSet<Curriculum> Curriculums { get; set; }
        public DbSet<Major> Majors { get; set; }
        public DbSet<MajorMaster> MajorMasters { get; set; }
        public DbSet<CourseCategory> CourseCategories { get; set; }
        public DbSet<ComponentType> ComponentTypes { get; set; }
        public DbSet<GroupType> GroupTypes { get; set; }
        public DbSet<ComponentGroup> ComponentGroups { get; set; }
        public DbSet<ComponentCourse> ComponentCourses { get; set; }
        public DbSet<Course> Courses { get; set; }
        public DbSet<CourseCodeRequest> CourseCodeRequests { get; set; }
        public DbSet<Lecturer> Lecturers { get; set; }
        public DbSet<LecturerMajorRole> LecturerMajorRoles { get; set; }
        public DbSet<LecturerQualification> LecturerQualifications { get; set; }
        public DbSet<CurriculumTransfer> CurriculumTransfers { get; set; }
        public DbSet<CurriculumTransferCourse> CurriculumTransferCourses { get; set; }
        public DbSet<ShortCourseTransfer> ShortCourseTransfers { get; set; }
    }
}