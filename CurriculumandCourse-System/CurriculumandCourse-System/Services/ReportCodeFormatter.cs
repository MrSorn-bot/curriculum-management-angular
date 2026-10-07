namespace CurriculumandCourse_System.Services;
public static class ReportCodeFormatter
{
    public static string FormatCourseCode(string? code)
    {
        var value = code?.Trim() ?? string.Empty;
        return value.Length == 0 ? string.Empty : value.StartsWith("C", StringComparison.OrdinalIgnoreCase) ? "C" + value[1..] : "C" + value;
    }
}
