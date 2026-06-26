using Microsoft.EntityFrameworkCore;

namespace Stroke.Scaffold;

public partial class StrokeDbContext : DbContext
{
    public StrokeDbContext(string connectionString)
        : base(CreateOptions(connectionString))
    {
    }

    private static DbContextOptions<StrokeDbContext> CreateOptions(string connectionString)
    {
        var builder = new DbContextOptionsBuilder<StrokeDbContext>();
        builder.UseSqlite(connectionString);
        return builder.Options;
    }
}
