using Core.Specifications;
using CurriculumManagement.Models;
using CurriculumModel = CurriculumManagement.Models.Curriculum;
using MajorModel = CurriculumManagement.Models.Major;

namespace CurriculumandCourse_System.Specifications.SimilarityCheck;

public sealed class CourseSimilarityCandidatesSpecification : BaseSpecification<Course>
{
    public CourseSimilarityCandidatesSpecification(
        int? excludeId,
        string? codePrefix,
        string? nameThFragment,
        string? nameEnFragment,
        string? descriptionThFragment,
        string? descriptionEnFragment,
        int limit)
        : base(x =>
            (!excludeId.HasValue || x.CourseId != excludeId.Value) &&
            ((codePrefix != null && x.CourseCode != null && x.CourseCode.Replace(" ", "").Contains(codePrefix)) ||
             (nameThFragment != null && x.CourseNameTh.Contains(nameThFragment)) ||
             (nameEnFragment != null && x.CourseNameEn != null && x.CourseNameEn.Contains(nameEnFragment)) ||
             (descriptionThFragment != null && x.DescriptionTh != null && x.DescriptionTh.Contains(descriptionThFragment)) ||
             (descriptionEnFragment != null && x.DescriptionEn != null && x.DescriptionEn.Contains(descriptionEnFragment))))
    {
        ApplyOrderByDescending(x => x.CourseId);
        ApplyPaging(0, limit);
    }
}

public sealed class CurriculumSimilarityCandidatesSpecification : BaseSpecification<CurriculumModel>
{
    public CurriculumSimilarityCandidatesSpecification(
        int? excludeId,
        string? codePrefix,
        string? nameThFragment,
        string? nameEnFragment,
        int limit)
        : base(x =>
            (!excludeId.HasValue || x.CurriculumId != excludeId.Value) &&
            ((codePrefix != null && x.CurriculumCode.Replace(" ", "").Contains(codePrefix)) ||
             (nameThFragment != null && x.CurriculumNameTh.Contains(nameThFragment)) ||
             (nameEnFragment != null && x.CurriculumNameEn != null && x.CurriculumNameEn.Contains(nameEnFragment))))
    {
        ApplyOrderByDescending(x => x.CurriculumYear);
        ApplyPaging(0, limit);
    }
}

public sealed class MajorSimilarityCandidatesSpecification : BaseSpecification<MajorModel>
{
    public MajorSimilarityCandidatesSpecification(
        int? excludeId,
        int? curriculumId,
        short? curriculumYear,
        string? nameThFragment,
        string? nameEnFragment,
        string? descriptionFragment,
        int limit)
        : base(x =>
            (!excludeId.HasValue || x.MajorId != excludeId.Value) &&
            (!curriculumId.HasValue || x.CurriculumId == curriculumId.Value || x.Curriculum.CurriculumYear == curriculumYear) &&
            ((nameThFragment != null && x.MajorNameTh.Contains(nameThFragment)) ||
             (nameEnFragment != null && x.MajorNameEn != null && x.MajorNameEn.Contains(nameEnFragment)) ||
             (descriptionFragment != null && x.Description != null && x.Description.Contains(descriptionFragment)) ||
             (curriculumYear.HasValue && x.Curriculum.CurriculumYear == curriculumYear.Value) ||
             (curriculumId.HasValue && x.CurriculumId == curriculumId.Value)))
    {
        ApplyOrderByDescending(x => x.MajorId);
        ApplyPaging(0, limit);
    }
}
