using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Mawaeed.Web.Data;

/// <summary>بتستخدمها أدوات dotnet-ef وقت توليد الميجريشنز بس.</summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite("Data Source=mawaeed-design.db")
            .Options;

        return new AppDbContext(options);
    }
}
