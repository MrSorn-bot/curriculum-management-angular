using CurriculumandCourse_System.Models.DTOs.SimilarityCheck;

namespace CurriculumandCourse_System.Services.Interfaces;

public interface ISimilarityCheckService
{
    Task<IReadOnlyList<SimilarityCheckResultDto>> CheckCoursesAsync(
        CourseSimilarityCheckRequestDto request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SimilarityCheckResultDto>> CheckCurriculumsAsync(
        CurriculumSimilarityCheckRequestDto request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SimilarityCheckResultDto>> CheckMajorsAsync(
        MajorSimilarityCheckRequestDto request,
        CancellationToken cancellationToken = default);
}
