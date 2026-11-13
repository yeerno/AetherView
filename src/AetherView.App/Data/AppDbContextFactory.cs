using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace AetherView.App.Data;

public sealed class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        string databasePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AetherView",
            "aetherview.db");
        Directory.CreateDirectory(Path.GetDirectoryName(databasePath)!);
        DbContextOptionsBuilder<AppDbContext> options = new();
        options.UseSqlite($"Data Source={databasePath}");

        return new AppDbContext(options.Options);
    }
}
