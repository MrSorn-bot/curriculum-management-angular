using System.Linq.Expressions;

namespace Core.Specifications;

/// <summary>
/// ช่วยค้นหาแบบหลายคำ: แยกคำค้นด้วยช่องว่าง แล้วทุกคำต้องพบในฟิลด์ใดฟิลด์หนึ่ง
/// เช่น "CS ปัญญา 2569" จะเจอรายวิชาที่รหัสมี CS, ชื่อมี ปัญญา และปีเป็น 2569
/// </summary>
public static class SearchTerms
{
    private const int MaxTerms = 8;

    public static string[] Split(string? search)
    {
        if (string.IsNullOrWhiteSpace(search))
            return [];

        return search
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            // ตัดวงเล็บ/เครื่องหมายที่ติดคำ และทิ้งคำที่เป็นเครื่องหมายล้วน เช่น "-"
            .Select(t => t.Trim('(', ')', '[', ']', ',', ';', ':'))
            .Where(t => t.Length > 0 && t.Any(char.IsLetterOrDigit))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(MaxTerms)
            .ToArray();
    }

    /// <summary>
    /// รวมเงื่อนไขของแต่ละคำด้วย AND; คืน null ถ้าไม่มีคำค้น
    /// </summary>
    public static Expression<Func<T, bool>>? MatchAll<T>(
        string? search,
        Func<string, Expression<Func<T, bool>>> termMatches)
    {
        Expression<Func<T, bool>>? result = null;
        foreach (var term in Split(search))
        {
            var next = termMatches(term);
            result = result is null ? next : result.AndAlso(next);
        }
        return result;
    }

    public static Expression<Func<T, bool>> AndAlso<T>(
        this Expression<Func<T, bool>> left, Expression<Func<T, bool>> right)
        => Combine(left, right, Expression.AndAlso);

    public static Expression<Func<T, bool>> OrElse<T>(
        this Expression<Func<T, bool>> left, Expression<Func<T, bool>> right)
        => Combine(left, right, Expression.OrElse);

    private static Expression<Func<T, bool>> Combine<T>(
        Expression<Func<T, bool>> left,
        Expression<Func<T, bool>> right,
        Func<Expression, Expression, BinaryExpression> merge)
    {
        var parameter = left.Parameters[0];
        var rightBody = new ReplaceParameter(right.Parameters[0], parameter).Visit(right.Body);
        return Expression.Lambda<Func<T, bool>>(merge(left.Body, rightBody), parameter);
    }

    private sealed class ReplaceParameter(ParameterExpression from, ParameterExpression to) : ExpressionVisitor
    {
        protected override Expression VisitParameter(ParameterExpression node)
            => node == from ? to : base.VisitParameter(node);
    }
}
