using Core.Interfaces;
using CurriculumandCourse_System.Models.DTOs.SimilarityCheck;
using CurriculumandCourse_System.Services.Interfaces;
using CurriculumandCourse_System.Specifications.SimilarityCheck;
using CurriculumManagement.Models;
using MajorModel = CurriculumManagement.Models.Major;

namespace CurriculumandCourse_System.Services;

public sealed class SimilarityCheckService : ISimilarityCheckService
{
    public const int NameSimilarityThreshold = 80;
    public const int DescriptionSimilarityThreshold = 75;
    public const int CodeSimilarityThreshold = 80;
    private const int CandidateLimit = 200;
    private const int ResultLimit = 50;
    private const int MaximumComparedTextLength = 1000;

    private readonly IGenericRepository<Course> _courses;
    private readonly IGenericRepository<Curriculum> _curriculums;
    private readonly IGenericRepository<MajorModel> _majors;

    public SimilarityCheckService(
        IGenericRepository<Course> courses,
        IGenericRepository<Curriculum> curriculums,
        IGenericRepository<MajorModel> majors)
    {
        _courses = courses;
        _curriculums = curriculums;
        _majors = majors;
    }

    public async Task<IReadOnlyList<SimilarityCheckResultDto>> CheckCoursesAsync(
        CourseSimilarityCheckRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ValidateCourseRequest(request);

        var normalizedCode = NormalizeCode(request.Code);
        var candidates = await _courses.ListAsync(
            new CourseSimilarityCandidatesSpecification(
                request.EntityId,
                Prefix(normalizedCode, 4),
                CandidateFragment(request.NameTh),
                CandidateFragment(request.NameEn),
                CandidateFragment(request.DescriptionTh),
                CandidateFragment(request.DescriptionEn),
                CandidateLimit),
            cancellationToken);

        return candidates
            .Select(candidate => BuildCourseResult(request, candidate, normalizedCode))
            .Where(result => result.MatchType is "EXACT" or "SIMILAR")
            .OrderBy(result => result.MatchType == "EXACT" ? 0 : 1)
            .ThenByDescending(MaximumScore)
            .Take(ResultLimit)
            .ToList();
    }

    public async Task<IReadOnlyList<SimilarityCheckResultDto>> CheckCurriculumsAsync(
        CurriculumSimilarityCheckRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ValidateCurriculumRequest(request);

        var normalizedCode = NormalizeCode(request.Code);
        var candidates = await _curriculums.ListAsync(
            new CurriculumSimilarityCandidatesSpecification(
                request.EntityId,
                Prefix(normalizedCode, 4),
                CandidateFragment(request.NameTh),
                CandidateFragment(request.NameEn),
                CandidateLimit),
            cancellationToken);

        return candidates
            .Select(candidate => BuildCurriculumResult(request, candidate, normalizedCode))
            .Where(result => result.MatchType is "EXACT" or "SIMILAR")
            .OrderBy(result => result.MatchType == "EXACT" ? 0 : 1)
            .ThenByDescending(MaximumScore)
            .Take(ResultLimit)
            .ToList();
    }

    public async Task<IReadOnlyList<SimilarityCheckResultDto>> CheckMajorsAsync(
        MajorSimilarityCheckRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ValidateMajorRequest(request);

        var nameThFragment = CandidateFragment(request.NameTh);
        var nameEnFragment = CandidateFragment(request.NameEn);
        var descriptionFragment = CandidateFragment(request.Description);

        var candidates = await _majors.ListAsync(
            new MajorSimilarityCandidatesSpecification(
                request.EntityId,
                request.CurriculumId,
                request.CurriculumYear,
                nameThFragment,
                nameEnFragment,
                descriptionFragment,
                CandidateLimit),
            cancellationToken);

        return candidates
            .Select(candidate => BuildMajorResult(request, candidate))
            .Where(result => result.MatchType is "EXACT" or "SIMILAR")
            .OrderBy(result => result.MatchType == "EXACT" ? 0 : 1)
            .ThenByDescending(MaximumScore)
            .Take(ResultLimit)
            .ToList();
    }

    private static SimilarityCheckResultDto BuildCourseResult(
        CourseSimilarityCheckRequestDto request,
        Course candidate,
        string normalizedCode)
    {
        var candidateCode = NormalizeCode(candidate.CourseCode);
        var codeSimilarity = Similarity(normalizedCode, candidateCode);
        var nameSimilarity = BestSimilarity(
            (request.NameTh, candidate.CourseNameTh),
            (request.NameEn, candidate.CourseNameEn));
        var descriptionSimilarity = BestNullableSimilarity(
            (request.DescriptionTh, candidate.DescriptionTh),
            (request.DescriptionEn, candidate.DescriptionEn));
        var codeMatch = normalizedCode.Length > 0 && normalizedCode == candidateCode;
        var exact = codeMatch && request.CourseYear == candidate.CourseYear;
        var similar = nameSimilarity >= NameSimilarityThreshold ||
                      descriptionSimilarity >= DescriptionSimilarityThreshold ||
                      codeSimilarity >= CodeSimilarityThreshold;

        return new SimilarityCheckResultDto
        {
            EntityId = candidate.CourseId,
            Code = candidate.CourseCode,
            NameTh = candidate.CourseNameTh,
            NameEn = candidate.CourseNameEn,
            Year = candidate.CourseYear,
            MatchType = exact ? "EXACT" : similar ? "SIMILAR" : "NORMAL",
            CodeMatch = codeMatch,
            CodeSimilarity = codeSimilarity,
            NameSimilarity = nameSimilarity,
            DescriptionSimilarity = descriptionSimilarity
        };
    }

    private static SimilarityCheckResultDto BuildCurriculumResult(
        CurriculumSimilarityCheckRequestDto request,
        Curriculum candidate,
        string normalizedCode)
    {
        var candidateCode = NormalizeCode(candidate.CurriculumCode);
        var codeSimilarity = Similarity(normalizedCode, candidateCode);
        var nameSimilarity = BestSimilarity(
            (request.NameTh, candidate.CurriculumNameTh),
            (request.NameEn, candidate.CurriculumNameEn));
        var codeMatch = normalizedCode.Length > 0 && normalizedCode == candidateCode;
        var exact = codeMatch && request.CurriculumYear == candidate.CurriculumYear;
        var similar = nameSimilarity >= NameSimilarityThreshold;

        return new SimilarityCheckResultDto
        {
            EntityId = candidate.CurriculumId,
            Code = candidate.CurriculumCode,
            NameTh = candidate.CurriculumNameTh,
            NameEn = candidate.CurriculumNameEn,
            Year = candidate.CurriculumYear,
            MatchType = exact ? "EXACT" : similar ? "SIMILAR" : "NORMAL",
            CodeMatch = codeMatch,
            CodeSimilarity = codeSimilarity,
            NameSimilarity = nameSimilarity
        };
    }

    private static SimilarityCheckResultDto BuildMajorResult(
        MajorSimilarityCheckRequestDto request,
        MajorModel candidate)
    {
        var nameSimilarity = BestSimilarity(
            (request.NameTh, candidate.MajorNameTh),
            (request.NameEn, candidate.MajorNameEn));
        var descriptionSimilarity = BestNullableSimilarity(
            (request.Description, candidate.Description));

        var sameCurriculum = request.CurriculumId.HasValue && candidate.CurriculumId == request.CurriculumId.Value;
        var exactName = NormalizeText(request.NameTh) == NormalizeText(candidate.MajorNameTh) ||
                        (!string.IsNullOrWhiteSpace(request.NameEn) && !string.IsNullOrWhiteSpace(candidate.MajorNameEn) &&
                         NormalizeText(request.NameEn) == NormalizeText(candidate.MajorNameEn));
        var exact = sameCurriculum && exactName;
        var similar = nameSimilarity >= NameSimilarityThreshold ||
                      descriptionSimilarity >= DescriptionSimilarityThreshold;

        return new SimilarityCheckResultDto
        {
            EntityId = candidate.MajorId,
            Code = null,
            NameTh = candidate.MajorNameTh,
            NameEn = candidate.MajorNameEn,
            Year = candidate.Curriculum?.CurriculumYear,
            MatchType = exact ? "EXACT" : similar ? "SIMILAR" : "NORMAL",
            CodeMatch = false,
            CodeSimilarity = 0,
            NameSimilarity = nameSimilarity,
            DescriptionSimilarity = descriptionSimilarity,
            ContextCode = candidate.Curriculum?.CurriculumCode,
            ContextName = candidate.Curriculum?.CurriculumNameTh
        };
    }

    private static void ValidateCourseRequest(CourseSimilarityCheckRequestDto request)
    {
        if (string.IsNullOrWhiteSpace(request.Code) &&
            string.IsNullOrWhiteSpace(request.NameTh) &&
            string.IsNullOrWhiteSpace(request.NameEn) &&
            string.IsNullOrWhiteSpace(request.DescriptionTh) &&
            string.IsNullOrWhiteSpace(request.DescriptionEn))
            throw new ArgumentException("กรุณาระบุข้อมูลรายวิชาที่ต้องการตรวจสอบ");
    }

    private static void ValidateCurriculumRequest(CurriculumSimilarityCheckRequestDto request)
    {
        if (string.IsNullOrWhiteSpace(request.Code) &&
            string.IsNullOrWhiteSpace(request.NameTh) &&
            string.IsNullOrWhiteSpace(request.NameEn))
            throw new ArgumentException("กรุณาระบุข้อมูลหลักสูตรที่ต้องการตรวจสอบ");
    }

    private static void ValidateMajorRequest(MajorSimilarityCheckRequestDto request)
    {
        if (string.IsNullOrWhiteSpace(request.NameTh) &&
            string.IsNullOrWhiteSpace(request.NameEn) &&
            string.IsNullOrWhiteSpace(request.Description))
            throw new ArgumentException("กรุณาระบุข้อมูลสาขาวิชาที่ต้องการตรวจสอบ");
    }

    private static int MaximumScore(SimilarityCheckResultDto result)
        => Math.Max(result.CodeSimilarity, Math.Max(result.NameSimilarity, result.DescriptionSimilarity ?? 0));

    private static int BestSimilarity(params (string? Left, string? Right)[] pairs)
        => pairs
            .Where(pair => !string.IsNullOrWhiteSpace(pair.Left) && !string.IsNullOrWhiteSpace(pair.Right))
            .Select(pair => Similarity(NormalizeText(pair.Left), NormalizeText(pair.Right)))
            .DefaultIfEmpty(0)
            .Max();

    private static int? BestNullableSimilarity(params (string? Left, string? Right)[] pairs)
    {
        var scores = pairs
            .Where(pair => !string.IsNullOrWhiteSpace(pair.Left) && !string.IsNullOrWhiteSpace(pair.Right))
            .Select(pair => Similarity(NormalizeText(pair.Left), NormalizeText(pair.Right)))
            .ToArray();
        return scores.Length == 0 ? null : scores.Max();
    }

    private static int Similarity(string left, string right)
    {
        if (left.Length == 0 || right.Length == 0) return 0;
        if (left == right) return 100;

        var distance = Levenshtein(left, right);
        return (int)Math.Round((1d - (double)distance / Math.Max(left.Length, right.Length)) * 100d);
    }

    private static int Levenshtein(string left, string right)
    {
        if (left.Length > MaximumComparedTextLength) left = left[..MaximumComparedTextLength];
        if (right.Length > MaximumComparedTextLength) right = right[..MaximumComparedTextLength];
        if (left.Length < right.Length) (left, right) = (right, left);

        var previous = new int[right.Length + 1];
        var current = new int[right.Length + 1];
        for (var j = 0; j <= right.Length; j++) previous[j] = j;

        for (var i = 1; i <= left.Length; i++)
        {
            current[0] = i;
            for (var j = 1; j <= right.Length; j++)
            {
                var cost = left[i - 1] == right[j - 1] ? 0 : 1;
                current[j] = Math.Min(
                    Math.Min(current[j - 1] + 1, previous[j] + 1),
                    previous[j - 1] + cost);
            }
            (previous, current) = (current, previous);
        }

        return previous[right.Length];
    }

    private static string NormalizeText(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;
        var normalized = string.Join(' ', value.Trim().ToLowerInvariant()
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return normalized.Length <= MaximumComparedTextLength
            ? normalized
            : normalized[..MaximumComparedTextLength];
    }

    private static string NormalizeCode(string? value)
        => string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : string.Concat(value.Where(character => !char.IsWhiteSpace(character))).ToUpperInvariant();

    private static string? CandidateFragment(string? value)
    {
        var normalized = NormalizeText(value);
        if (normalized.Length == 0) return null;

        var token = normalized
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(part => part.Length >= 3 && part is not "หลักสูตร")
            .OrderByDescending(part => part.Length)
            .FirstOrDefault() ?? normalized;
        return Prefix(token, 16);
    }

    private static string? Prefix(string value, int length)
        => value.Length == 0 ? null : value[..Math.Min(length, value.Length)];
}
