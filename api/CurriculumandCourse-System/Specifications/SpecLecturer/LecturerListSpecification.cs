using CurriculumandCourse_System.Models.DTOs.Common;
using Core.Specifications;
using CurriculumandCourse_System.Models.DTOs.Lecturer;

namespace CurriculumandCourse_System.Specifications.SpecLecturer;

public sealed class LecturerListSpecification
    : BaseSpecification<CurriculumManagement.Models.Lecturer, LecturerDto>
{
    public LecturerListSpecification(LecturerQueryParams query, bool includePrivate)
        : base(l =>
            (string.IsNullOrWhiteSpace(query.Status) ||
             l.Status == query.Status) &&
            (string.IsNullOrWhiteSpace(query.Position) ||
             l.Position == query.Position) &&
            (string.IsNullOrWhiteSpace(query.AcademicRank) ||
             l.AcademicRank == query.AcademicRank) &&
            (!query.MajorId.HasValue || l.LecturerMajorRoles.Any(x => x.MajorId == query.MajorId.Value)) &&
            (string.IsNullOrWhiteSpace(query.RoleType) || l.LecturerMajorRoles.Any(x => x.RoleType == query.RoleType)) &&
            (string.IsNullOrWhiteSpace(query.Search) ||
             l.LecturerNameTh.Contains(query.Search) ||
             (l.LecturerNameEn != null && l.LecturerNameEn.Contains(query.Search)) ||
             (l.PrefixTh != null && l.PrefixTh.Contains(query.Search)) ||
             (l.Position != null && l.Position.Contains(query.Search)) ||
             (l.AcademicRank != null && l.AcademicRank.Contains(query.Search)) ||
             (includePrivate && l.Email != null && l.Email.Contains(query.Search)) ||
             (includePrivate && l.Phone != null && l.Phone.Contains(query.Search))))
    {
        switch (query.Sort)
        {
            case "nameDesc":
                ApplyOrderByDescending(l => l.LecturerNameTh);
                break;
            case "idAsc":
                ApplyOrderBy(l => l.LecturerId);
                break;
            case "idDesc":
                ApplyOrderByDescending(l => l.LecturerId);
                break;
            case "positionAsc":
                ApplyOrderBy(l => l.Position!);
                break;
            case "positionDesc":
                ApplyOrderByDescending(l => l.Position!);
                break;
            case "academicRankAsc":
                ApplyOrderBy(l => l.AcademicRank!);
                break;
            case "academicRankDesc":
                ApplyOrderByDescending(l => l.AcademicRank!);
                break;
            default:
                ApplyOrderBy(l => l.LecturerNameTh);
                break;
        }

        ApplyPaging(query.Skip(), query.PageSize);

        ApplySelect(l => new LecturerDto
        {
            LecturerId = l.LecturerId,
            PrefixTh = l.PrefixTh,
            LecturerNameTh = l.LecturerNameTh,
            LecturerNameEn = l.LecturerNameEn,
            Position = l.Position,
            AcademicRank = l.AcademicRank,
            Email = includePrivate ? l.Email : null,
            Phone = includePrivate ? l.Phone : null,
            Status = l.Status,
            ImagePath = l.ImagePath
            ,RoleCount = l.LecturerMajorRoles.Count
            ,MajorCount = l.LecturerMajorRoles.Select(x => x.MajorId).Distinct().Count()
        });
    }
}
