using CurriculumandCourse_System.Data;
using Microsoft.EntityFrameworkCore;

namespace CurriculumandCourse_System.Services;

/// <summary>Centralizes safe, database-authoritative ordering changes.</summary>
internal static class SortOrderManager
{
    public static async Task<int> NextAsync<T>(IQueryable<T> scope, Func<T, int> order, CancellationToken ct) where T : class
        => (await scope.AsNoTracking().ToListAsync(ct)).Select(order).DefaultIfEmpty(0).Max() + 1;

    public static async Task ReorderAsync<T>(ApplicationDbContext db, IQueryable<T> scope, T current,
        Func<T, int> getOrder, Action<T, int> setOrder, int newOrder, CancellationToken ct) where T : class
    {
        var items = (await scope.ToListAsync(ct)).OrderBy(getOrder).ToList();
        var oldOrder = getOrder(current);
        if (newOrder < 1 || newOrder > items.Count)
            throw new ArgumentException($"SortOrder must be between 1 and {items.Count}.");
        if (newOrder == oldOrder) return;

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        // Keep temporary values positive: deployments may have a database CHECK constraint
        // for SortOrder > 0.  Moving every row to a disjoint range also avoids unique-index collisions.
        var temporaryBase = items.Max(getOrder) + items.Count + 1;
        var temporaryIndex = 0;
        foreach (var item in items.Where(x => !ReferenceEquals(x, current)))
            setOrder(item, temporaryBase + temporaryIndex++);
        setOrder(current, temporaryBase + temporaryIndex);
        await db.SaveChangesAsync(ct);

        var ordered = items.Where(x => !ReferenceEquals(x, current)).OrderBy(getOrder).ToList();
        ordered.Insert(newOrder - 1, current);
        for (var index = 0; index < ordered.Count; index++) setOrder(ordered[index], index + 1);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    public static async Task NormalizeAfterDeleteAsync<T>(ApplicationDbContext db, IQueryable<T> scope,
        Func<T, int> getOrder, Action<T, int> setOrder, CancellationToken ct) where T : class
    {
        var items = (await scope.ToListAsync(ct)).OrderBy(getOrder).ToList();
        var temporaryBase = items.Select(getOrder).DefaultIfEmpty(0).Max() + items.Count + 1;
        for (var index = 0; index < items.Count; index++) setOrder(items[index], temporaryBase + index);
        await db.SaveChangesAsync(ct);
        for (var index = 0; index < items.Count; index++) setOrder(items[index], index + 1);
        await db.SaveChangesAsync(ct);
    }
}
