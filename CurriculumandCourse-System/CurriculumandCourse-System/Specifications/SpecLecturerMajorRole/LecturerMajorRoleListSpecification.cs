using Core.Specifications;
using CurriculumandCourse_System.Models.DTOs.LecturerMajorRole;

namespace CurriculumandCourse_System.Specifications.SpecLecturerMajorRole;

public sealed class LecturerMajorRoleListSpecification
    : BaseSpecification<CurriculumManagement.Models.LecturerMajorRole, LecturerMajorRoleDto>
{
    public LecturerMajorRoleListSpecification(LecturerMajorRoleQueryParams query)
        : base(lmr =>
            (!query.LecturerId.HasValue ||
             lmr.LecturerId == query.LecturerId.Value) &&
            (!query.MajorId.HasValue ||
             lmr.MajorId == query.MajorId.Value) &&
            (!query.CurriculumId.HasValue ||
             lmr.Major.CurriculumId == query.CurriculumId.Value) &&
            (string.IsNullOrWhiteSpace(query.RoleType) ||
             lmr.RoleType == query.RoleType) &&
            (!query.ActiveOn.HasValue || lmr.StartDate <= query.ActiveOn.Value) &&
            (string.IsNullOrWhiteSpace(query.Search) ||
             lmr.RoleType.Contains(query.Search) ||
             lmr.Lecturer.LecturerNameTh.Contains(query.Search) ||
             (lmr.Lecturer.LecturerNameEn != null && lmr.Lecturer.LecturerNameEn.Contains(query.Search)) ||
             (lmr.Lecturer.AcademicRank != null && lmr.Lecturer.AcademicRank.Contains(query.Search)) ||
             lmr.Major.MajorNameTh.Contains(query.Search) ||
             (lmr.Major.MajorNameEn != null && lmr.Major.MajorNameEn.Contains(query.Search)) ||
             (lmr.Remark != null && lmr.Remark.Contains(query.Search))))
    {
        switch (query.Sort)
        {
            case "lecturerDesc":
                ApplyOrderByDescending(lmr => lmr.Lecturer.LecturerNameTh);
                break;
            case "majorAsc":
                ApplyOrderBy(lmr => lmr.Major.MajorNameTh);
                break;
            case "majorDesc":
                ApplyOrderByDescending(lmr => lmr.Major.MajorNameTh);
                break;
            case "roleAsc":
                ApplyOrderBy(lmr => lmr.RoleType);
                break;
            case "roleDesc":
                ApplyOrderByDescending(lmr => lmr.RoleType);
                break;
            case "startDateAsc":
                ApplyOrderBy(lmr => lmr.StartDate);
                break;
            case "startDateDesc":
                ApplyOrderByDescending(lmr => lmr.StartDate);
                break;
            case "sortOrderDesc":
                ApplyOrderByDescending(lmr => lmr.SortOrder);
                break;
            default:
                ApplyOrderBy(lmr => lmr.SortOrder);
                break;
        }

        var pageIndex = query.PageIndex < 1 ? 1 : query.PageIndex;
        var pageSize = query.PageSize < 1 ? 20 : query.PageSize;
        ApplyPaging((pageIndex - 1) * pageSize, pageSize);

        ApplySelect(lmr => new LecturerMajorRoleDto
        {
            LecturerMajorRoleId = lmr.LecturerMajorRoleId,
            LecturerId = lmr.LecturerId,
            LecturerNameTh = lmr.Lecturer.LecturerNameTh,
            LecturerNameEn = lmr.Lecturer.LecturerNameEn,
            PrefixTh = lmr.Lecturer.PrefixTh,
            AcademicRank = lmr.Lecturer.AcademicRank,
            LecturerImagePath = lmr.Lecturer.ImagePath,
            LecturerStatus = lmr.Lecturer.Status,
            MajorId = lmr.MajorId,
            MajorNameTh = lmr.Major.MajorNameTh,
            MajorNameEn = lmr.Major.MajorNameEn,
            CurriculumId = lmr.Major.CurriculumId,
            CurriculumCode = lmr.Major.Curriculum.CurriculumCode,
            CurriculumNameTh = lmr.Major.Curriculum.CurriculumNameTh,
            RoleType = lmr.RoleType,
            StartDate = lmr.StartDate,
            Remark = lmr.Remark,
            SortOrder = lmr.SortOrder
        });
    }
}
