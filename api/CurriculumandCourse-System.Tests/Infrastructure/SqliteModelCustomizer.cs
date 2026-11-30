using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace CurriculumandCourse_System.Tests.Infrastructure;

/// <summary>
/// The production model uses SQL Server column types such as nvarchar(max), which SQLite
/// cannot parse. Tests drop those explicit types so SQLite picks its own (TEXT, INTEGER...).
/// </summary>
internal sealed class SqliteModelCustomizer : RelationalModelCustomizer
{
    public SqliteModelCustomizer(ModelCustomizerDependencies dependencies) : base(dependencies) { }

    public override void Customize(ModelBuilder modelBuilder, DbContext context)
    {
        base.Customize(modelBuilder, context);

        foreach (var property in modelBuilder.Model.GetEntityTypes().SelectMany(e => e.GetProperties()))
        {
            if (property.GetColumnType() is { } type && type.Contains("(max)", StringComparison.OrdinalIgnoreCase))
                property.SetColumnType(null);
        }
    }
}
