using Core.Specifications;
using CurriculumandCourse_System.Models.DTOs.LecturerQualification;

namespace CurriculumandCourse_System.Specifications.SpecLecturerQualification;

public sealed class LecturerQualificationListSpecification
    : BaseSpecification<CurriculumManagement.Models.LecturerQualification, LecturerQualificationDto>
{
    public LecturerQualificationListSpecification(LecturerQualificationQueryParams query)
        : base(lq =>
            (!query.LecturerId.HasValue ||
             lq.LecturerId == query.LecturerId.Value) &&
            (string.IsNullOrWhiteSpace(query.DegreeLevel) ||
             lq.DegreeLevel == query.DegreeLevel) &&
            (!query.GraduationYear.HasValue ||
             lq.GraduationYear == query.GraduationYear.Value) &&
            (string.IsNullOrWhiteSpace(query.Search) ||
             lq.Lecturer.LecturerNameTh.Contains(query.Search) ||
             (lq.Lecturer.LecturerNameEn != null && lq.Lecturer.LecturerNameEn.Contains(query.Search)) ||
             lq.DegreeLevel.Contains(query.Search) ||
             lq.DegreeNameTh.Contains(query.Search) ||
             (lq.DegreeNameEn != null && lq.DegreeNameEn.Contains(query.Search)) ||
             (lq.MajorFieldTh != null && lq.MajorFieldTh.Contains(query.Search)) ||
             (lq.MajorFieldEn != null && lq.MajorFieldEn.Contains(query.Search)) ||
             (lq.UniversityNameTh != null && lq.UniversityNameTh.Contains(query.Search)) ||
             (lq.UniversityNameEn != null && lq.UniversityNameEn.Contains(query.Search)) ||
             (lq.Remark != null && lq.Remark.Contains(query.Search))))
    {
        switch (query.Sort)
        {
            case "lecturerDesc":
                ApplyOrderByDescending(lq => lq.Lecturer.LecturerNameTh);
                break;
            case "degreeLevelAsc":
                ApplyOrderBy(lq => lq.DegreeLevel);
                break;
            case "degreeLevelDesc":
                ApplyOrderByDescending(lq => lq.DegreeLevel);
                break;
            case "graduationYearAsc":
                ApplyOrderBy(lq => lq.GraduationYear);
                break;
            case "graduationYearDesc":
                ApplyOrderByDescending(lq => lq.GraduationYear);
                break;
            case "idAsc":
                ApplyOrderBy(lq => lq.QualificationId);
                break;
            case "idDesc":
                ApplyOrderByDescending(lq => lq.QualificationId);
                break;
            default:
                ApplyOrderBy(lq => lq.Lecturer.LecturerNameTh);
                break;
        }

        var pageIndex = query.PageIndex < 1 ? 1 : query.PageIndex;
        var pageSize = query.PageSize < 1 ? 20 : query.PageSize;
        ApplyPaging((pageIndex - 1) * pageSize, pageSize);

        ApplySelect(lq => new LecturerQualificationDto
        {
            QualificationId = lq.QualificationId,
            LecturerId = lq.LecturerId,
            LecturerNameTh = lq.Lecturer.LecturerNameTh,
            LecturerNameEn = lq.Lecturer.LecturerNameEn,
            DegreeLevel = lq.DegreeLevel,
            DegreeNameTh = lq.DegreeNameTh,
            DegreeNameEn = lq.DegreeNameEn,
            MajorFieldTh = lq.MajorFieldTh,
            MajorFieldEn = lq.MajorFieldEn,
            UniversityNameTh = lq.UniversityNameTh,
            UniversityNameEn = lq.UniversityNameEn,
            GraduationYear = lq.GraduationYear,
            Remark = lq.Remark
        });
    }
}
